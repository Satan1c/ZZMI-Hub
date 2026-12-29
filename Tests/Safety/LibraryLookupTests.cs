using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Safety.Steps;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class LibraryLookupTests : IDisposable
{
	private const string User = "a/deep/mod.ini";

	private static readonly string[] Names = ["ResourceBody", "resourcebody", "ResourceHair", "ResourceNew", "CommandListRenamed", "ResourceNowhere"];
	private static readonly string[] Endings = [@"\mod.ini", @"\DEEP\mod.ini", @"\a\second.ini", @"\eep\mod.ini", @"\c"];

	private readonly OutdatedMods _mods = new();
	private readonly List<Exception> _differences = [];
	private int _checked;

	public LibraryLookupTests()
	{
		_mods.Write("a/mod.ini", "[ResourceBody]\n[CommandListOwn]\nps-t3 = ref ResourceHair\n");
		_mods.Write("a/second.ini", "namespace = Shared\n[CommandListShared]\nps-t3 = ref ResourceBody\n");
		_mods.Write(User, "[CommandListDeep]\nps-t3 = ref ResourceBody\n");
		_mods.Write("ab/mod.ini", "namespace = Other\n[ResourceHair]\nfilename = ResourceBody\n");
		_mods.Write("c/mod.ini", "namespace = shared\n[CommandListC]\nrun = CommandListOwn\n");
		_mods.Write("DISABLED d/mod.ini", "[CommandListD]\nps-t3 = ref ResourceNowhere\n");
	}

	public void Dispose() => _mods.Dispose();

	[Fact]
	public void The_answers_are_right_before_any_change() => AssertRightAfter(run => run);

	[Fact]
	public void The_answers_follow_an_edit() => AssertRightAfter(run => run.Then("a", Bind("ResourceNew")).Then("c", Bind("ResourceNew")));

	[Fact]
	public void The_answers_follow_a_name_that_is_no_longer_used() =>
		AssertRightAfter(run => run.Then("a", StepActions.RemoveSections));

	[Fact]
	public void The_answers_follow_renamed_sections() => AssertRightAfter(run => run.Then("a", Rename).Then("c", Rename));

	[Fact]
	public void The_answers_follow_a_changed_namespace() => AssertRightAfter(run => run.Then("c", StepActions.ChangeNamespace));

	[Fact]
	public void The_answers_forget_the_changes_of_a_failed_mod() =>
		AssertRightAfter(run => run.Then("a", Bind("ResourceNew")).ThenAll(AssertLikeWalk).Then("a", StepActions.Fail));

	[Fact]
	public void The_answers_ignore_what_a_preview_changes() => AssertRightAfter(run => run.Then("a", mod =>
	{
		var preview = mod.Copy();
		Bind("ResourceNew")(preview);
		AssertLikeWalk(preview);
	}));

	[Fact]
	public void The_answers_leave_out_an_ini_that_the_run_creates() => AssertRightAfter(run => run.Then("a", mod =>
	{
		var path = _mods.PathOf("a/created.ini");
		var created = new ModContext(mod.Workspace, path, IniDocument.Parse("[CommandListNew]\n", path));
		Bind("ResourceNew")(created);
		StepActions.Write(path, created.Ini.ToText())(mod);
	}));

	private void AssertRightAfter(Func<StepRun, StepRun> change)
	{
		change(new StepRun(_mods).ThenAll(AssertLikeWalk)).ThenAll(AssertLikeWalk).ThenWhenAllAreDone().ThenAll(AssertLikeWalk).Commit();

		Assert.True(_checked > 0);
		Assert.Empty(_differences);
	}

	private void AssertLikeWalk(ModContext mod)
	{
		_checked++;

		if (Record.Exception(() => CompareWithWalk(mod)) is { } difference)
			_differences.Add(difference);
	}

	private static void CompareWithWalk(ModContext mod)
	{
		var library = mod.Workspace.Mods;

		Assert.All(Names, name => Assert.Equal(IsUsedOutside(mod, name), mod.Workspace.UsedNames.IsUsedOutside(mod, name)));
		Assert.All(Endings, ending => Assert.Equal(library.Where(other => EndsWith(other, ending)), mod.Workspace.PathEndings.Find(ending)));
		Assert.All(Names, name => Assert.Equal(NamespacesUsing(mod.Workspace, name), mod.Workspace.Namespaces.By(NamesIn).Find([name])));
		Assert.Equal(library.Where(other => RelatedMods.AreRelated(mod, other)), RelatedMods.Of(mod));
		Assert.Equal([mod, .. library.Where(other => other != mod && AreTogether(mod, other))], ModGroups.Of(mod));
	}

	private static bool IsUsedOutside(ModContext mod, string name) =>
		mod.Workspace.Mods.Any(other => other.IniPath != mod.IniPath && UsedNames.In(other.Ini).Contains(name, StringComparer.OrdinalIgnoreCase));

	private static HashSet<NamespaceCache> NamespacesUsing(ModWorkspace workspace, string name) =>
		[.. workspace.ReadNamespaces().Where(group => NamesIn(group).Contains(name, StringComparer.OrdinalIgnoreCase))];

	private static IEnumerable<string> NamesIn(NamespaceCache group) => group.Members.SelectMany(member => UsedNames.In(member.Ini));

	private static bool EndsWith(ModContext mod, string ending) =>
		mod.IniPath.Replace('/', '\\').EndsWith(ending, StringComparison.OrdinalIgnoreCase);

	private static bool AreTogether(ModContext mod, ModContext other) =>
		mod.Directory == other.Directory
		&& (mod.Namespace is null || other.Namespace is null || mod.Namespace.Equals(other.Namespace, StringComparison.OrdinalIgnoreCase));

	private static Action<ModContext> Bind(string resource) => mod =>
	{
		mod.Ini.Sections[^1].Body.Add(new IniEntry("ps-t4", "ref " + resource));
		mod.IniEditedSilently();
	};

	private static void Rename(ModContext mod)
	{
		mod.Ini.Rename(mod.Ini.Sections[0], "CommandListRenamed");
		mod.Ini.Sections[^1].Body.Add(new IniEntry("run", "CommandListRenamed"));
		mod.IniEditedSilently();
	}
}
