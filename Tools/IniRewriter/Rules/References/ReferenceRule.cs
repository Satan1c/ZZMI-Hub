using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.References;

public sealed class ReferenceRule : IIniRule
{
	private static readonly HashSet<string> ZzmiCommandLists = new(["CommandListSkinTexture"], StringComparer.OrdinalIgnoreCase);

	public void Apply(ModContext mod, string step, bool fix)
	{
		var missing = mod.Analysis.Resources.Values.Where(r => r.FullPath is not null && !mod.Files.Exists(r.FullPath));
		foreach (var resource in missing)
			mod.Report.Error(step, ReportSubject.Of(resource.Section), MessageCode.FileNotFound);

		ShaderFiles.ReportMissing(mod, step);

		var references = References(mod.Ini).ToList();
		foreach (var use in references.DistinctBy(r => (r.Section, r.Name)).Where(r => !IsDefined(mod, r.Name)))
		{
			var about = new ReportSubject(use.Section, use.Line);
			switch (Resolve(mod, use.Name))
			{
				case { Kind: NameResolution.Undefined }:
					mod.Report.Error(step, about, MessageCode.UndefinedName, use.Name);
					break;
				case { Kind: NameResolution.NamespaceMissing, Namespace: var ns }:
					mod.Report.Error(step, about, MessageCode.NamespaceMissing, use.Name, ns);
					break;
				case { Kind: NameResolution.NotInNamespace, Namespace: var ns }:
					mod.Report.Error(step, about, MessageCode.NotInNamespace, use.Name, ns);
					break;
			}
		}

		foreach (var unused in Unused(mod, references))
			mod.Report.Detail(step, ReportSubject.Of(unused), MessageCode.NeverUsed);
	}

	private static ResolvedName Resolve(ModContext mod, string name)
	{
		if (name.Equals(ZzmiTtl.Draw, StringComparison.OrdinalIgnoreCase) || ZzmiCommandLists.Contains(name))
			return new ResolvedName(NameResolution.Defined);

		if (mod.Workspace.Install is { } install)
			return install.Resolve(name, install.NamespaceOf(mod.IniPath, mod.Ini));

		return new ResolvedName(name.Contains('\\') ? NameResolution.Defined : NameResolution.Undefined);
	}

	private static bool IsDefined(ModContext mod, string name) =>
		name.StartsWith("BuiltIn", StringComparison.OrdinalIgnoreCase) || mod.ResolveSection(name) is not null;

	private static IEnumerable<Reference> References(IniDocument ini) =>
		ini.Walk()
			.Where(e => e.Section.Kind is not (IniSectionKind.Include or IniSectionKind.Resource))
			.SelectMany(e => new[] { ModAnalysis.ResourceName(e.Entry.ValueCode), e.Section.Kind.IsCommandList() ? e.Entry.Key : "" }
				.Select(name => new Reference(e.Section.Name, name, e.Entry.Line)))
			.Where(r => IniSectionKinds.Classify(r.Name) is IniSectionKind.Resource or IniSectionKind.CommandList or IniSectionKind.CustomShader
				&& !r.Name.Contains(' '));

	private static IEnumerable<IniSection> Unused(ModContext mod, List<Reference> references)
	{
		var used = references.Concat(mod.NamespaceGroup.Skip(1).SelectMany(peer => References(peer.Ini)))
			.Select(r => r.Name)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		var run = mod.Ini.Namespace is null
			? mod.Ini.Sections.Where(s => s.Kind is IniSectionKind.CommandList or IniSectionKind.CustomShader)
			: [];

		return mod.Analysis.Resources.Values.Select(r => r.Section).Concat(run).Where(s => !used.Contains(s.Name));
	}
}

internal readonly record struct Reference(string Section, string Name, int Line);
