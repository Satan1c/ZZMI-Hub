using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Game;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnreadableModTests : IDisposable
{
	private const string UsesUnknownNamespace = OutdatedMods.Ini + "[CommandListDraw]\nrun = CommandList\\Gone\\Draw\n";

	internal static readonly string NestedTooDeep = "[CommandListDeep]\n" + string.Concat(Enumerable.Repeat("if $a == 1\n", 1000));

	private const int MaxIniBytes = 64 * 1024 * 1024;

	private readonly OutdatedMods _mods = new();

	public UnreadableModTests()
	{
		_mods.Write("bad/pack/mod.ini", NestedTooDeep);
		_mods.Write("free/mod.ini", OutdatedMods.Ini);
	}

	public void Dispose() => _mods.Dispose();

	[Theory]
	[InlineData("bad/above.ini")]
	[InlineData("bad/pack/beside.ini")]
	[InlineData("bad/pack/deep/below.ini")]
	public void Mods_around_it_are_left_alone(string mod) => AssertLeftAlone(mod, OutdatedMods.Ini);

	[Fact]
	public void A_mod_that_loads_a_file_from_its_folder_is_left_alone() =>
		AssertLeftAlone("user/mod.ini", OutdatedMods.Ini + BufferOf("..\\bad\\pack\\body.buf"));

	[Theory]
	[InlineData("run = CommandList\\Gone\\Draw")]
	[InlineData("$own = $\\Gone\\value")]
	public void A_mod_that_uses_a_namespace_nobody_defines_is_left_alone(string line) =>
		AssertLeftAlone("user/mod.ini", $"{OutdatedMods.Ini}[Constants]\nglobal $own = 0\n[CommandListDraw]\n{line}\n");

	[Theory]
	[InlineData("run = CommandList\\Library\\Draw")]
	[InlineData("run = CommandList\\TTL\\Draw")]
	[InlineData("run = BuiltInCommandListUnbindAllRenderTargets")]
	public void A_mod_that_uses_what_others_define_is_updated(string line)
	{
		_mods.Write("library/mod.ini", "namespace = Library\n[CommandListDraw]\n");
		_mods.Write("user/mod.ini", $"{OutdatedMods.Ini}[CommandListDraw]\n{line}\n");

		_mods.Run("hash");

		Assert.True(_mods.IsUpdated("user/mod.ini"));
	}

	[Fact]
	public void A_mod_that_uses_what_the_installation_defines_is_updated()
	{
		File.WriteAllText(Path.Combine(_mods.Install, "library.ini"), "namespace = Library\n[CommandListDraw]\n");
		File.AppendAllText(Path.Combine(_mods.Install, "d3dx.ini"), "\n[Include]\ninclude_recursive = Mods\ninclude = library.ini\n");
		_mods.Write("user/mod.ini", OutdatedMods.Ini + "[CommandListDraw]\nrun = CommandList\\Library\\Draw\n");

		_mods.Run("hash");

		Assert.True(_mods.IsUpdated("user/mod.ini"));
	}

	[Fact]
	public void Mods_that_share_something_with_one_left_alone_are_left_alone_too()
	{
		_mods.Write("first/mod.ini", "namespace = One\n" + UsesUnknownNamespace);
		_mods.Write("second/mod.ini", "namespace = One\n" + OutdatedMods.Ini + BufferOf("..\\buffers\\body.buf"));
		_mods.Write("third/mod.ini", "namespace = Two\n" + OutdatedMods.Ini + BufferOf("..\\buffers\\body.buf"));
		_mods.Write("fourth/mod.ini", "namespace = Two\n" + OutdatedMods.Ini);

		_mods.Run("hash");

		Assert.All(["first", "second", "third", "fourth"], mod => Assert.False(_mods.IsUpdated(mod + "/mod.ini")));
		Assert.True(_mods.IsUpdated("free/mod.ini"));
	}

	[Fact]
	public void Without_it_an_unknown_namespace_is_no_reason_to_leave_a_mod_alone()
	{
		using var mods = new OutdatedMods();
		mods.Write("mod.ini", UsesUnknownNamespace);

		mods.Run("hash");

		Assert.True(mods.IsUpdated("mod.ini"));
	}

	[Fact]
	public void A_file_without_permission_does_not_stop_the_other_mods()
	{
		Assert.SkipWhen(!OperatingSystem.IsWindows() && Environment.IsPrivilegedProcess, "Needs a file that permissions can close.");
		_mods.Write("closed/mod.ini", OutdatedMods.Ini);
		using var closed = new LockedFile(_mods.PathOf("closed/mod.ini"));

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.True(_mods.IsUpdated("free/mod.ini"));
	}

	[Theory]
	[InlineData(MaxIniBytes, 0)]
	[InlineData(MaxIniBytes + 1, 2)]
	public void An_ini_that_is_too_large_does_not_stop_the_other_mods(int length, int exitCode)
	{
		using var mods = new OutdatedMods("free/mod.ini");
		mods.Write("large/mod.ini", OutdatedMods.Ini + new string(' ', length - OutdatedMods.Ini.Length));

		var run = mods.Run("hash");

		Assert.Equal(exitCode, run.ExitCode);
		Assert.Equal(exitCode != 0, run.Output.Contains("mod.ini is larger than 64 MB"));
		Assert.Equal(exitCode == 0, mods.IsUpdated("large/mod.ini"));
		Assert.True(mods.IsUpdated("free/mod.ini"));
	}

	[Fact]
	public void An_installation_that_loads_it_does_not_stop_the_other_mods()
	{
		var errors = RunReport.Read(_mods.Run("lint", "--json").Output).Where(message => message.Level == ReportLevel.Error);

		Assert.StartsWith(_mods.PathOf("bad"), Assert.Single(errors).Entry);
	}

	[Fact]
	public void The_json_report_ends_with_the_same_code()
	{
		_mods.Write("user/mod.ini", UsesUnknownNamespace + BufferOf("missing.buf"));

		Assert.Equal(2, _mods.Run("hash", "--json").ExitCode);
	}

	private static string BufferOf(string file) => $"[ResourceBody]\ntype = Buffer\nfilename = {file}\n";

	private void AssertLeftAlone(string mod, string ini)
	{
		_mods.Write(mod, ini);

		var run = _mods.Run("hash");

		Assert.Equal(2, run.ExitCode);
		Assert.Contains(mod, run.Output.Replace('\\', '/'));
		Assert.False(_mods.IsUpdated(mod));
		Assert.True(_mods.IsUpdated("free/mod.ini"));
	}
}
