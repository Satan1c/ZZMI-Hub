using System.Runtime.Versioning;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Safety.Packs;

[Trait("Area", "Safety")]
public sealed class PackUpdateTests : IDisposable
{
	private readonly InstalledPack _pack = new();

	public PackUpdateTests() => _pack.Publish("New");

	public void Dispose() => _pack.Dispose();

	[Fact]
	public void An_update_is_offered_until_it_is_installed()
	{
		Assert.Equal(UpdateState.Available, _pack.Check().State);
		Assert.Equal(UpdateState.Updated, _pack.Update().State);
		Assert.Equal(UpdateState.UpToDate, _pack.Check().State);

		_pack.Publish("Newer");

		Assert.Equal(UpdateState.Available, _pack.Check().State);
	}

	[Fact]
	public void An_update_replaces_the_whole_pack()
	{
		_pack.Write("only-old.txt", "");

		_pack.Update();

		Assert.Equal("New", _pack.Name);
		Assert.False(File.Exists(_pack.PathOf("only-old.txt")));
		Assert.False(Directory.Exists(_pack.PathOf(".git")));
		Assert.Equal([InstalledPack.Id], _pack.Folders);
	}

	[Fact]
	public void A_pack_with_lines_that_do_not_fit_is_installed()
	{
		_pack.Source.Write("messages.csv", "key,text\nNoSuchText,x\n").Commit(DateTimeOffset.UnixEpoch);

		Assert.Equal(UpdateState.Updated, _pack.Update().State);
	}

	[Fact]
	public void What_an_interrupted_update_left_is_cleared()
	{
		Directory.CreateDirectory(Path.Combine(_pack.Folder, $".{InstalledPack.Id}.replaced"));

		_pack.Update();

		Assert.Equal("New", _pack.Name);
		Assert.Equal([InstalledPack.Id], _pack.Folders);
	}

	[Fact]
	public void A_pack_that_an_interrupted_update_moved_away_is_put_back()
	{
		_pack.Source.Delete("manifest.json").Commit(DateTimeOffset.UnixEpoch);
		Directory.Move(Path.Combine(_pack.Folder, InstalledPack.Id), Path.Combine(_pack.Folder, $".{InstalledPack.Id}.replaced"));

		Assert.Equal(UpdateState.Failed, _pack.Update().State);

		Assert.Equal("Old", _pack.Name);
		Assert.Equal([InstalledPack.Id], _pack.Folders);
	}

	[Fact]
	[UnsupportedOSPlatform("windows")]
	public void An_old_pack_that_cannot_be_deleted_does_not_undo_the_update()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "This test closes a folder with a Unix mode.");
		Assert.SkipWhen(Environment.IsPrivilegedProcess, Permissions.DoNotStop);
		_pack.Write("closed/file.txt", "");
		File.SetUnixFileMode(_pack.PathOf("closed"), UnixFileMode.UserRead | UnixFileMode.UserExecute);

		var update = _pack.Update();
		File.SetUnixFileMode(Path.Combine(_pack.Folder, $".{InstalledPack.Id}.replaced", "closed"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

		Assert.Equal(UpdateState.Updated, update.State);
		Assert.Equal("New", _pack.Name);
	}

	[Fact]
	public void A_pack_in_use_stays_as_it_is()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to move a folder with an open file.");

		using (File.OpenRead(_pack.PathOf("manifest.json")))
			Assert.Equal(UpdateState.Failed, _pack.Update().State);

		Assert.Equal("Old", _pack.Name);
		Assert.Equal([InstalledPack.Id], _pack.Folders);
	}

	[Fact]
	public void A_cancelled_update_leaves_the_pack_as_it_is()
	{
		Assert.ThrowsAny<OperationCanceledException>(() => _pack.Update(new CancellationToken(canceled: true)));

		Assert.Equal("Old", _pack.Name);
		Assert.Equal([InstalledPack.Id], _pack.Folders);
	}
}
