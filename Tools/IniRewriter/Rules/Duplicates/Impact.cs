using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;

internal enum ImpactGrade
{
	Identical,
	Texture,
	Mesh,
	MeshList,
	Other,
}

internal readonly partial record struct Impact(ImpactGrade Grade, string? Reason = null)
{
	[GeneratedRegex(@"^(?:vb\d+|ib)$", RegexOptions.IgnoreCase)]
	private static partial Regex MeshSlotRegex();

	[GeneratedRegex($@"^(?:[pv]s-t\d+|{SlotPatterns.TextureFilter})$", RegexOptions.IgnoreCase)]
	private static partial Regex TextureSlotRegex();

	[GeneratedRegex($@"^(?:ib|vb\d+|[vphdcg]s-t\d+|{SlotPatterns.TextureFilter}|this)$", RegexOptions.IgnoreCase)]
	private static partial Regex BindingKeyRegex();

	private static readonly string[] TextureExtensions = [".dds", ".png", ".jpg", ".jpeg", ".tga"];
	private static readonly string[] MeshExtensions = [".buf", ".ib"];

	public static Impact Of(ModContext mod, IniSection loser, ResolvedSection winner)
	{
		if (SameSection.Of(mod, loser, winner))
			return new Impact(ImpactGrade.Identical);

		return loser.Kind switch
		{
			IniSectionKind.Resource => OfResource(mod, loser, winner.Section),
			IniSectionKind.CommandList or IniSectionKind.TextureOverride => OfList(mod, [loser, winner.Section]),
			_ => new Impact(ImpactGrade.Other),
		};
	}

	private static Impact OfResource(ModContext mod, IniSection loser, IniSection winner)
	{
		var slots = BoundSlots(mod, loser.Name);
		var files = new[] { loser.Value("filename"), winner.Value("filename") }.OfType<string>().ToList();

		if (slots.Find(MeshSlotRegex().IsMatch) is { } slot)
			return Mesh(slot.ToLowerInvariant());

		if (files.Find(file => HasExtension(file, MeshExtensions)) is { } buffer)
			return Mesh(Path.GetExtension(buffer.Trim().Trim('"')).ToLowerInvariant());

		var texture = files.Exists(file => HasExtension(file, TextureExtensions))
			|| slots.Count > 0 && slots.TrueForAll(TextureSlotRegex().IsMatch);

		return new Impact(texture ? ImpactGrade.Texture : ImpactGrade.Other);
	}

	private static Impact OfList(ModContext mod, IniSection[] definitions)
	{
		var isOverride = definitions[0].Kind == IniSectionKind.TextureOverride;
		var entries = definitions.SelectMany(definition => mod.NamespaceAnalysis.Expand(definition)).Select(scoped => scoped.Entry);
		var reason = entries.Select(entry => MeshReason(entry, isOverride)).FirstOrDefault(found => found is not null);

		return reason is null ? new Impact(ImpactGrade.Other) : new Impact(ImpactGrade.MeshList, reason);
	}

	private static string? MeshReason(IniEntry entry, bool isOverride)
	{
		if (MeshSlotRegex().IsMatch(entry.Key))
			return entry.Key.ToLowerInvariant();

		if (!isOverride)
			return null;

		if (entry.Is("handling") && entry.ValueCode.Trim().Equals("skip", StringComparison.OrdinalIgnoreCase))
			return "handling = skip";

		return entry.Is("draw") || entry.Is("drawindexed") ? entry.Key.ToLowerInvariant() : null;
	}

	private static List<string> BoundSlots(ModContext mod, string name) =>
		mod.NamespaceGroup
			.SelectMany(member => member.Ini.Walk())
			.Where(scoped => BindingKeyRegex().IsMatch(scoped.Entry.Key)
				&& ModAnalysis.ResourceName(scoped.Entry.ValueCode).Equals(name, StringComparison.OrdinalIgnoreCase))
			.Select(scoped => scoped.Entry.Key)
			.ToList();

	private static bool HasExtension(string file, string[] extensions) =>
		extensions.Contains(Path.GetExtension(file.Trim().Trim('"')), StringComparer.OrdinalIgnoreCase);

	private static Impact Mesh(string reason) => new(ImpactGrade.Mesh, reason);
}
