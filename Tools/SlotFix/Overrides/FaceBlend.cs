using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Renames;
using ZZMI_Hub.Tools.Shared.Planning;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal static class FaceBlend
{
	public static void Run(SlotRun run, List<ComponentSections> components)
	{
		foreach (var component in components)
		{
			if (BlendHash(run, component) is { } blend)
				Merge(run, component, blend);
		}
	}

	private static string? BlendHash(SlotRun run, ComponentSections component)
	{
		if (!component.Match.Component.Equals("Face", StringComparison.OrdinalIgnoreCase)
			|| component.Source.HasGeometry || component.Source.Blend is not { } blend)
			return null;

		var index = run.Options.Index!;
		if (index.Find(blend).Any(r => r.Kind != HashKind.Blend || r.Owner != component.Name)
			|| ModCommandLists.Mods(run.Mod).SelectMany(m => m.Ini.OfKind(IniSectionKind.TextureOverride))
				.Any(s => string.Equals(s.Setting("hash"), blend, StringComparison.OrdinalIgnoreCase)))
			return null;

		return blend;
	}

	private static void Merge(SlotRun run, ComponentSections component, string blend)
	{
		var sections = component.Ib.Where(run.Ini.Sections.Contains).ToList();
		var parts = sections.Select(s => ReadPart(component, s)).OfType<FacePart>().OrderBy(p => p.FirstIndex).ToList();
		if (parts.Count == 0 || parts.Count != sections.Count || !parts.Any(p => p.Commands.Any(TextureFamily.Zzmi.IsRun))
			|| parts.Select(p => p.FirstIndex).Distinct().Count() != parts.Count
			|| parts.Select(p => Priority(p.Section)).Distinct().Count() != 1)
			return;

		if (parts.Any(p => p.Commands.Any(TextureLines.IsSkinRun))
			&& ModCommandLists.Find(run, TextureLines.SkinTexture) is not null)
			return;

		var branches = Branches(parts);
		var survivor = sections[0];
		var stem = Naming.ComponentStem(component.Match);
		var name = Naming.Unique("TextureOverride" + stem + "Blend", n => run.Mod.ResolveSection(n) is not null);

		foreach (var part in sections.Skip(1))
			run.Remove(part);

		survivor.Set("hash", blend);
		survivor.Body.RemoveAll(n => n is IniEntry e && !e.Is("hash") && !e.Is("match_priority"));
		IniNodes.AddBeforeTail(survivor.Body, IniNodes.If(PartBranches.IndexedPass, [branches]));
		run.Ini.Rename(survivor, name);
		run.Edited(survivor, MessageCode.PartSectionsRekeyed, component.Name, parts.Count);

		RenameResources(run, stem, parts);
	}

	private static FacePart? ReadPart(ComponentSections component, IniSection section)
	{
		var count = section.IntSetting("match_index_count");
		if (component.SourceOf(section) != component.Source || section.IntSetting("match_first_index") is not >= 0
			|| (section.Setting("match_index_count") is not null && count is not >= 0)
			|| PartLookup.Find(component.Source, section) is not { } part
			|| section.Body.Any(n => n is not (IniBlank or IniComment) && (n is not IniEntry e || !Allowed(e))))
			return null;

		var commands = section.Body.OfType<IniEntry>()
			.Where(e => !e.Is("hash") && !e.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase)).ToList();

		return new FacePart(section, part.FirstIndex, count, commands);
	}

	private static bool Allowed(IniEntry entry) => entry.Modifiers.Count == 0
		&& (entry.Is("hash") || entry.Is("match_first_index") || entry.Is("match_index_count") || entry.Is("match_priority")
			|| TextureFamily.Zzmi.Writes(entry.Key) || TextureFamily.Zzmi.IsRun(entry) || TextureLines.IsSkinRun(entry));

	private static string Priority(IniSection section) => section.Setting("match_priority")?.Trim() ?? "0";

	private static IniConditional Branches(List<FacePart> parts)
	{
		var block = new IniConditional();
		foreach (var part in parts)
		{
			var condition = PartBranches.Condition(part.FirstIndex, part.IndexCount);
			var branch = new IniBranch(block.Branches.Count == 0 ? BranchKind.If : BranchKind.ElseIf, condition);
			branch.Body.AddRange(part.Commands.Select(IniNodes.Fresh));
			block.Branches.Add(branch);
		}

		return block;
	}

	private static void RenameResources(SlotRun run, string stem, List<FacePart> parts)
	{
		if (run.Ini.Namespace is not null)
			return;

		var legacy = "Resource" + stem + "Face";
		var renames = parts.SelectMany(p => p.Commands).Where(e => TextureFamily.Zzmi.Writes(e.Key))
			.Select(e => ModAnalysis.ResourceName(e.ValueCode))
			.Distinct(StringComparer.OrdinalIgnoreCase).Where(n => n.StartsWith(legacy, StringComparison.OrdinalIgnoreCase))
			.Select(n => run.Ini.Find(n)).OfType<IniSection>()
			.Select(s => (Section: s, Name: "Resource" + stem + s.Name[legacy.Length..]))
			.Where(r => run.Mod.ResolveSection(r.Name) is null).ToList();

		if (renames.Count > 0)
			SectionRenames.Apply(run.Mod, run.Step, renames, [.. run.Mod.NamespaceGroup], MessageCode.Renamed);
	}

	private sealed record FacePart(IniSection Section, int FirstIndex, int? IndexCount, List<IniEntry> Commands);
}
