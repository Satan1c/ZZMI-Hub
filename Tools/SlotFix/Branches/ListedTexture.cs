using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Branches;

internal sealed record ListedTexture(IniSection? Override, IniSection List, string Slot, List<SwapBranch> Branches, List<IniNode> Tree)
{
	private static readonly string[] Keys = ["hash", "match_priority", "run"];

	public IniSection Source => Override ?? List;

	public IEnumerable<string> Paths => Branches.Select(b => b.Path);

	public IEnumerable<string> Resources => Branches.Select(b => Resource(b.Body)!);

	public string? ResourceAt(string path) => Branches.FirstOrDefault(b => b.Path == path) is { } branch ? Resource(branch.Body) : null;

	public static ListedTexture? Of(SlotRun run, TextureSection texture)
	{
		if (SlotTexture.SlotOf(texture.Slot) is not { } slot || ListOf(run, texture.Section) is not { } list)
			return null;

		var tree = run.Swaps.Of(list)!;

		return new ListedTexture(texture.Section, list, slot, Leaves(tree), tree);
	}

	public static ListedTexture OfRegister(IniSection list, string slot, List<IniNode> tree) => new(null, list, slot, Leaves(tree), tree);

	private static List<SwapBranch> Leaves(List<IniNode> tree) => [.. SwapBranch.Of(tree).Where(b => Resource(b.Body) is not null)];

	public static IniSection? ListOf(SlotRun run, IniSection section) =>
		CalledList(run, section) is { } list && run.Swaps.Of(list) is not null ? list : null;

	public static IniSection? UnreadList(SlotRun run, IniSection section) =>
		CalledList(run, section) is { } list && run.Swaps.IsLeft(list) ? list : null;

	private static IniSection? CalledList(SlotRun run, IniSection section)
	{
		if (!IniNodes.OnlyHasKeys(section, Keys) || section.Body.OfType<IniEntry>().Where(e => e.Is("run")).ToList() is not [var call])
			return null;

		var list = run.Mod.ResolveSection(call.ValueCode.Trim())?.Section;

		return list is { Kind: IniSectionKind.CommandList } && run.Ini.Sections.Contains(list) ? list : null;
	}

	private static string? Resource(List<IniNode> body) =>
		body.OfType<IniEntry>().FirstOrDefault(e => e.Is("this") || SlotTexture.IsRegister(e.Key)) is { } line ? ModAnalysis.ResourceName(line.ValueCode) : null;
}
