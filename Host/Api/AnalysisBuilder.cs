using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tools.Inspector;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Host.Api;

internal static class AnalysisBuilder
{
	public static ApiAnalysisReport Build(ApiAnalyzeRequest request)
	{
		if (!File.Exists(request.Path) && !Directory.Exists(request.Path))
			return ApiAnalysisReport.Failed(Message.Of(MessageCode.PathMissing, request.Path));

		var notes = new List<Message>();
		var index = request.Identify ? TryLoad(request.DataPath, notes) : null;
		var workspace = ModWorkspace.Open(request.Path, request.IncludeDisabled, request.Workers);
		var chosen = ModSelection.Choose(workspace, request.Mods, notes);

		var variables = new WorkspaceVariables(workspace);
		var lint = request.Lint ? LintStep(index) : null;

		var ahead = RunAhead.Try(chosen, largestGroup: int.MaxValue, mod => Ini(mod, index, new WorkspaceVariables(mod.Workspace), lint));
		var mods = chosen.Select(mod => ahead.GetValueOrDefault(mod) ?? Analysed(mod, index, variables, lint)).ToList();

		return new ApiAnalysisReport { Notes = ApiMessage.From(notes), Mods = mods };
	}

	private static IModStep LintStep(FixerIndex? index) =>
		ToolCatalog.Lint.Create(index is null ? new ToolServices() : new ToolServices().Add(index), new ToolSettings());

	private static FixerIndex? TryLoad(string? dataPath, List<Message> notes)
	{
		try
		{
			var (index, description) = FixerDataSource.Load(dataPath);
			notes.Add(description);
			return index;
		}
		catch (MessageException exception)
		{
			notes.Add(Message.Of(MessageCode.NotIdentified).Because(exception.Payload));
			return null;
		}
	}

	private static ApiIniAnalysis Analysed(ModContext mod, FixerIndex? index, WorkspaceVariables variables, IModStep? lint)
	{
		if (mod.Skipped)
			return Unanalysed(mod, mod.Report.Entries.Select(entry => entry.Message));

		try
		{
			return Ini(mod, index, variables, lint);
		}
		catch (Exception exception) when (exception is not OperationCanceledException)
		{
			return Unanalysed(mod, [Message.Describing(exception)]);
		}
	}

	private static ApiIniAnalysis Unanalysed(ModContext mod, IEnumerable<Message> errors) => new(
		mod.IniPath, null, [.. errors.Select(error => new ApiDiagnostic(DiagnosticSeverity.Error, ApiMessage.From(error), 0, null))], [], [], [], null, [], null);

	private static ApiIniAnalysis Ini(ModContext mod, FixerIndex? index, WorkspaceVariables variables, IModStep? lint) => new(
		mod.IniPath,
		mod.Ini.Namespace,
		Diagnostics(mod, lint),
		mod.Ini.Sections.Select(s => new ApiSection(s.Name, s.Kind, s.Line)).ToList(),
		mod.NamespaceAnalysis.Resources.Values.Select(Resource).ToList(),
		mod.NamespaceAnalysis.Overrides.Select(Override).ToList(),
		index is null ? null : Components(mod, index),
		variables.Of(mod),
		index is null ? null : Mixed(mod, index));

	private static List<ApiDiagnostic> Diagnostics(ModContext mod, IModStep? lint)
	{
		var parsed = mod.Ini.Diagnostics.Select(d => new ApiDiagnostic(d.Severity, ApiMessage.From(d.Message), d.Line, d.Section)).ToList();
		if (lint is null)
			return parsed;

		lint.Apply(mod);
		var known = parsed.Select(d => (d.Message.Code, d.Line)).ToHashSet();

		return [.. parsed, .. Linted(mod, known)];
	}

	private static IEnumerable<ApiDiagnostic> Linted(ModContext mod, HashSet<(int Code, int Line)> known)
	{
		foreach (var entry in mod.Report.Entries)
		{
			var line = entry.Subject?.Line ?? 0;
			if (Severity(entry.Level) is not { } severity || known.Contains(((int)entry.Code, line)))
				continue;

			yield return new ApiDiagnostic(severity, ApiMessage.From(entry.Message), line, entry.Subject?.Name, entry.Subject?.Lines is { Count: > 0 } lines ? lines : null);
		}
	}

	private static DiagnosticSeverity? Severity(ReportLevel level) => level switch
	{
		ReportLevel.Info => DiagnosticSeverity.Info,
		ReportLevel.Warning => DiagnosticSeverity.Warning,
		ReportLevel.Error => DiagnosticSeverity.Error,
		_ => null,
	};

	private static ApiResource Resource(ResourceInfo resource) =>
		new(resource.Name, resource.FileName, resource.FullPath, resource.FullPath is { } path && File.Exists(path), resource.Stride, resource.Format);

	private static ApiOverride Override(OverrideInfo info) => new(
		info.Section.Name,
		info.Hash,
		info.MatchFirstIndex,
		info.MatchIndexCount,
		info.Bindings.Select(b => new ApiBinding(KeyNames.Canonical(b.Slot), b.ResourceName, b.Entry.Section.Name, b.Entry.Entry.Line, Conditions(b.Entry))).ToList(),
		info.Draws.Select(Draw).ToList(),
		info.Section.Line,
		SettingLine(info, "hash"),
		SettingLine(info, "match_first_index"),
		SettingLine(info, "match_index_count"))
	{
		Settings = Settings(info.Section),
	};

	private static List<ApiSetting> Settings(IniSection section) =>
		section.Walk()
			.Where(e => OverrideKeys.IsSetting(e.Entry.Key) || e.Entry.Is(KeyNames.CheckTextureOverride))
			.Select(e => new ApiSetting(KeyNames.Canonical(e.Entry.Key), e.Entry.ValueCode, e.Entry.Line))
			.ToList();

	private static List<string> Conditions(ScopedEntry entry) => entry.Scope.Select(scope => scope.Branch.Condition ?? "else").ToList();

	private static int SettingLine(OverrideInfo info, string key) => info.Section.Walk().Where(key).FirstOrDefault()?.Entry.Line ?? 0;

	private static ApiDraw Draw(DrawCall draw) => new(
		draw.Kind, draw.Count, draw.Start, draw.BaseVertex, draw.ObjectName, draw.Entry.Section.Name,
		Conditions(draw.Entry), draw.Entry.Entry.Line);

	private static List<ApiComponent> Components(ModContext mod, FixerIndex index)
	{
		var plan = mod.Plan(index);
		var meshes = plan.Components
			.Select(c => new ApiComponent(c.Plan.Match.Character.Name, c.Plan.Match.Component, c.Plan.Match.Version,
				c.Plan.Match.Character.Latest().Index, c.Plan.Match.IsLatest, ApiMessage.From(c.Plan.Status()), ApiMessage.From(DescribeStep.Work(c.Plan))));

		return [.. meshes, .. plan.Fingerprint.LodComponents.Select(Lod)];
	}

	private static ApiComponent Lod(LodMatch lod) => new(
		lod.Component.Character.Name, lod.Component.Component, lod.Component.Version, lod.Component.Version, true,
		ApiMessage.From(ComponentPlan.For(lod.Component).Status()), [], lod.Level);

	private static ApiMessage? Mixed(ModContext mod, FixerIndex index)
	{
		var characters = mod.Plan(index).Fingerprint.MixedCharacters;
		return characters.Count > 0 ? ApiMessage.From(Message.Of(MessageCode.MadeForSeveral, string.Join(", ", characters))) : null;
	}
}
