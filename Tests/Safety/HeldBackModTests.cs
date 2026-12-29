using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class HeldBackModTests : IDisposable
{
	private const string List = "zzmi-hub-backups.txt";
	private const string AllStages = "format,split,texcoord,blend,hash,slotfix,dhash,ttl,lod,lint";
	private const string UsesBody = "\n[ResourceBody]\nfilename = ../body.buf\n";

	private const string Bad = "Hash/a-range-without-a-count-moves-too";

	private static readonly string[] Others =
	[
		"Hash/both-halves-of-a-part-keep-its-textures",
		"Hash/meshes-and-textures-follow-the-update",
		"SlotFix/a-face-with-the-games-mesh-is-hooked-by-its-blend",
		"SlotFix/fix-first-gives-what-slotfix-alone-does",
		"SlotFix/old-texture-hashes-follow-the-slot-they-had",
		"SlotFix/registers-become-slot-lines",
		"Stages/an-old-mod-is-current-after-one-run",
	];

	private readonly OutdatedMods _mods = new();
	private readonly TempFolder _outside = new();

	public enum Obstacle
	{
		UnusableList,
		LinkedIni,
		ClosedFolder,
		FolderAsBackup,
	}

	public static MatrixTheoryData<string, Obstacle> Runs => new(["fix,slotfix", AllStages], Enum.GetValues<Obstacle>());

	public void Dispose()
	{
		_mods.Dispose();
		_outside.Dispose();
	}

	[Theory]
	[MemberData(nameof(Runs))]
	public void The_other_mods_get_the_files_that_they_get_without_it(string tools, Obstacle obstacle)
	{
		var expected = Repair(tools, obstacle, Others.SelectMany(mod => new[] { "--mod", IniOf(mod) }));
		var actual = Repair(tools, obstacle, []);

		Assert.All(Others, mod => Assert.Contains(expected.Keys, file => file.StartsWith(mod, StringComparison.Ordinal)));
		FileSet.AssertEqual(expected, actual);
	}

	[Fact]
	public void Mods_that_share_files_with_it_stay_too_and_name_it()
	{
		_mods.Write("body.buf", "old");
		_mods.Write("a/mod.ini", OutdatedMods.Ini + UsesBody);
		_mods.Write("b/mod.ini", OutdatedMods.Ini + UsesBody);
		_mods.Write("c/mod.ini", OutdatedMods.Ini);
		_mods.Write("d/mod.ini", OutdatedMods.Ini);
		_mods.Write("own.buf", "old");
		Directory.CreateDirectory(_mods.PathOf("a/" + List));

		var result = new StepRun(_mods)
			.ThenAll(StepActions.Edit)
			.Then("b", StepActions.Write(_mods.PathOf("own.buf"), "new"))
			.Then("c", StepActions.Append(_mods.PathOf("own.buf")))
			.Commit();

		Assert.Equal([MessageCode.ModNotListed, MessageCode.ModSharesWithHeldBack, MessageCode.ModSharesWithHeldBack], Errors(result));
		Assert.Equal((false, false, false, true), (IsEdited("a"), IsEdited("b"), IsEdited("c"), IsEdited("d")));
		Assert.Equal("old", _mods.Read("own.buf"));
	}

	[Fact]
	public void Mods_of_its_namespace_stay_and_a_mod_that_looks_into_it_is_changed()
	{
		_mods.Write("a/mod.ini", "namespace = Shared\n[CommandListShared]\n");
		_mods.Write("b/mod.ini", "namespace = shared\n[ResourceB]\n");
		_mods.Write("c/mod.ini", "[TextureOverrideC]\nhash = 12345678\nrun = CommandList\\Shared\\Shared\n");
		Directory.CreateDirectory(_mods.PathOf("a/" + List));

		var result = new StepRun(_mods)
			.ThenAll(StepActions.Edit)
			.Then("c", mod => Assert.NotNull(mod.ResolveSection(@"CommandList\Shared\Shared")))
			.Commit();

		Assert.Equal([MessageCode.ModNotListed, MessageCode.ModSharesWithHeldBack], Errors(result));
		Assert.Equal((false, false, true), (IsEdited("a"), IsEdited("b"), IsEdited("c")));
	}

	[Fact]
	public void The_changes_of_the_others_are_reported_once()
	{
		_mods.Write("a/mod.ini", OutdatedMods.Ini);
		_mods.Write("b/mod.ini", OutdatedMods.Ini);
		Directory.CreateDirectory(_mods.PathOf("a/" + List));

		var result = new StepRun(_mods).ThenAll(StepActions.Edit).Commit();

		Assert.Equal(["a", "b"], result.Mods.Select(mod => mod.Name[..1]));
		Assert.All(result.Mods, mod => Assert.Single(mod.Report.Entries));
	}

	[Fact]
	public void Its_overrides_for_the_levels_of_detail_are_not_added_to_another_ini()
	{
		_mods.Write("a/far.ini", OutdatedMods.Ini + OverrideOf("FaceALoD1", "9b100000", 0) + OverrideOf("FaceALoD2", "9b200000", 6));
		_mods.Write("a/mod.ini", OverrideOf("FaceA", "9b000000", 0));
		Directory.CreateDirectory(_mods.PathOf("a/far.ini.back"));
		var before = _mods.Files();

		var run = HubProgram.Run("run", "hash,lod", _mods.Folder, "--data", _mods.Data);

		Assert.Contains("far.ini.back", run.Output);
		FileSet.AssertEqual(before, _mods.Files());
	}

	[Fact]
	public void What_only_the_given_up_plan_could_not_read_is_not_noted()
	{
		_mods.Write("a/mod.ini", OutdatedMods.Ini);
		var extra = Directory.CreateDirectory(Path.Combine(_mods.Install, "Extra")).FullName;
		File.AppendAllText(Path.Combine(_mods.Install, "d3dx.ini"), "include_recursive = Extra\n");
		Directory.CreateDirectory(_mods.PathOf("a/" + List));
		using var _ = new UnlistableFolder(extra);

		Assert.Contains(extra, Lint("--dry-run"));
		Assert.DoesNotContain(extra, Lint());

		string Lint(params string[] options) => HubProgram.Run(["run", "hash,lint", _mods.Folder, "--data", _mods.Data, .. options]).Output;
	}

	private FileSet Repair(string tools, Obstacle obstacle, IEnumerable<string> options)
	{
		if (Directory.Exists(_mods.Folder))
			Directory.Delete(_mods.Folder, recursive: true);

		foreach (var mod in Others.Append(Bad))
			ModCase.Load(mod).Input().Write(_mods.PathOf(mod));

		using var placed = Place(obstacle);
		var before = _mods.Files();
		HubProgram.Run(["run", tools, _mods.Folder, "--data", _mods.Data, .. options]);

		return _mods.Files().ChangedFrom(before).Without(file => file.EndsWith(List, StringComparison.Ordinal));
	}

	private IDisposable? Place(Obstacle obstacle)
	{
		var ini = _mods.PathOf(IniOf(Bad));

		switch (obstacle)
		{
			case Obstacle.UnusableList:
				Directory.CreateDirectory(Path.Combine(_mods.PathOf(Bad), List));
				break;

			case Obstacle.LinkedIni:
				var target = Path.Combine(_outside.Path, "mod.ini");
				File.Move(ini, target, overwrite: true);
				Link.ToFile(ini, target);
				break;

			case Obstacle.ClosedFolder:
				return new ReadOnlyFolder(_mods.PathOf(Bad));

			case Obstacle.FolderAsBackup:
				Directory.CreateDirectory(ini + ".back");
				break;
		}

		return null;
	}

	private bool IsEdited(string mod) => _mods.Read(mod + "/mod.ini").Contains(StepActions.EditMark);

	private static string OverrideOf(string part, string hash, int firstIndex) =>
		$"\n[TextureOverride{part}]\nhash = {hash}\nmatch_first_index = {firstIndex}\nhandling = skip\n";

	private static string IniOf(string mod) => $"{mod}/{ModCase.Load(mod).Input().Keys.Single(file => file.EndsWith(".ini", StringComparison.Ordinal))}";

	private static IEnumerable<MessageCode> Errors(PipelineResult result) =>
		result.Mods.SelectMany(mod => mod.Report.Entries).Where(entry => entry.Level == ReportLevel.Error).Select(entry => entry.Code);
}
