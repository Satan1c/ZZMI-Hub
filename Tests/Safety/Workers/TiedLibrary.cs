using System.Text;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Host;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety.Workers;

internal static class TiedLibrary
{
	private const string Original = "original";
	private const string Shared = "\n\n[CommandListShared]\nhandling = skip\n\n" + OutdatedMods.Ini;

	private const string CommonBuffer = "common.buf";
	private const string LostBuffer = "lost.buf";
	private const string Changing = "crossing/changes";
	private const string EditsLists = "crossing/edits-lists";
	private const string Lists = "crossing/lists";
	private const string NeedsBuffer = "crossing/needs-buffer";
	private const string NeedsName = "crossing/needs-name";
	private const string NeedsNamespace = "crossing/needs-namespace";
	private const string Failing = "fails";
	private const string FailingLater = "tied/third";

	private const string BoundInLists = "ps-t5";
	private const string User = "crossing/user/mod.ini";
	private const string CreatedIni = "Lod/each-level-gets-an-ini-of-its-own/Mod LoD1.ini";

	private static readonly string[] LeftAlone = [LostBuffer, "fails/mod.ini", "tied/first/mod.ini", "tied/other/mod.ini", "tied/third/mod.ini"];

	public static readonly FileSet Files = Create();

	public static IReadOnlyList<IModStep> Steps(OutdatedMods mods)
	{
		var services = new ToolServices().Add(FixerDataSource.Load(mods.Data).Index).Add(new RunChain([]));
		var tools = ToolCatalog.Create().Tools.Where(tool => tool.ChangesFiles && tool.Id != ToolIds.Layout).Append(ToolCatalog.Lint).ToList();

		return
		[
			Only(StepActions.ChangeNamespace, Changing),
			Only(BindNew, Changing),
			Only(StepActions.Append(mods.PathOf(CommonBuffer)), Changing),
			Only(EditFoundSection, EditsLists),
			Only(StepActions.Append(mods.PathOf(CommonBuffer)), NeedsBuffer),
			Only(EditIf(mod => mod.Workspace.IsUsedOutside(mod, "ResourceNew")), NeedsName),
			Only(EditIf(mod => mod.ResolveSection(@"CommandList\Moved\Shared") is not null), NeedsNamespace),
			Only(StepActions.Append(mods.PathOf(LostBuffer)), "tied/first"),
			Only(StepActions.Append(mods.PathOf(LostBuffer)), "tied/other"),
			Only(StepActions.Fail, Failing),
			.. ToolCatalog.Steps(tools, services, new ToolSettings().Set("separate-inis")),
			Only(StepActions.EditPeerSection, FailingLater),
			Only(StepActions.Fail, FailingLater),
		];
	}

	public static void AssertHasTies(FileSet result)
	{
		Assert.Equal(Original + "++", Encoding.UTF8.GetString(result[CommonBuffer]));
		Assert.All([NeedsName, NeedsNamespace], mod => Assert.Contains(StepActions.EditMark, Encoding.UTF8.GetString(result[mod + "/mod.ini"])));
		Assert.Contains(BoundInLists, Encoding.UTF8.GetString(result[Lists + "/mod.ini"]));
		Assert.NotEqual(Files[User], result[User]);
		Assert.Contains(CreatedIni, result.Keys);
		Assert.All(LeftAlone, file => Assert.Equal(Files[file], result[file]));
	}

	private static FileSet Create()
	{
		var library = new FileSet
		{
			[CommonBuffer] = Bytes(Original),
			[LostBuffer] = Bytes(Original),
			[Changing + "/mod.ini"] = Bytes("namespace = Old" + Shared),
			[EditsLists + "/mod.ini"] = Bytes(OutdatedMods.Ini),
			[Lists + "/mod.ini"] = Bytes("namespace = Lists" + Shared),
			[NeedsBuffer + "/mod.ini"] = Bytes(OutdatedMods.Ini),
			[NeedsName + "/mod.ini"] = Bytes(OutdatedMods.Ini),
			[NeedsNamespace + "/mod.ini"] = Bytes(OutdatedMods.Ini),
			[User] = Bytes(OutdatedMods.Ini + "run = CommandList\\Lists\\Shared\n"),
			[Failing + "/mod.ini"] = Bytes(OutdatedMods.Ini),
			["tied/first/mod.ini"] = Bytes("namespace = Tied" + Shared),
			["tied/other/mod.ini"] = Bytes(OutdatedMods.Ini),
			[FailingLater + "/mod.ini"] = Bytes("namespace = Tied" + Shared),
		};

		foreach (var mod in ModCases.All().Select(row => ModCase.Load(row.Data)).Where(mod => mod.Settings.ExitCode == 0 && IsOfTool(mod, "Hash", "Lod")))
			library = library.With(mod.Input().Select(file => KeyValuePair.Create($"{mod.Name}/{file.Key}", file.Value)));

		return library;
	}

	private static ActionStep Only(Action<ModContext> action, string folder) => new(mod =>
	{
		if (mod.Name.Replace('\\', '/').StartsWith(folder + '/', StringComparison.Ordinal))
			action(mod);
	});

	private static Action<ModContext> EditIf(Func<ModContext, bool> condition) => mod =>
	{
		if (condition(mod))
			StepActions.Edit(mod);
	};

	private static void BindNew(ModContext mod)
	{
		mod.Ini.Sections[^1].Body.Add(new IniEntry("ps-t4", "ref ResourceNew"));
		StepActions.Edit(mod);
	}

	private static void EditFoundSection(ModContext mod) =>
		mod.ResolveSection(@"CommandList\Lists\Shared")!.Section.Body.Add(new IniEntry(BoundInLists, "null"));

	private static bool IsOfTool(ModCase mod, params string[] tools) => tools.Contains(mod.Name.Split('/')[0]);

	private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
}
