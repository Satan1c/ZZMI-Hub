using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Data;

[Trait("Area", "Gui")]
public sealed class CloneCacheTests : IDisposable
{
	private readonly TempFolder _folder = new();

	public void Dispose() => _folder.Dispose();

	[Theory]
	[InlineData(512, "512 B")]
	[InlineData(1536, "1.5 KB")]
	[InlineData(3 * 1024 * 1024, "3.0 MB")]
	public async Task The_size_of_the_clones_is_shown(int bytes, string expected)
	{
		Fill(bytes);
		var cache = Cache();

		await cache.Refresh();

		Assert.Equal((true, expected), (cache.HasCache, cache.Size));
	}

	[Fact]
	public async Task Without_clones_there_is_nothing_to_show()
	{
		var cache = Cache();

		await cache.Refresh();

		Assert.False(cache.HasCache);
	}

	[Fact]
	public async Task Deleting_removes_clones_git_marked_read_only()
	{
		File.SetAttributes(Fill(10), FileAttributes.ReadOnly);
		var cache = Cache();
		await cache.Refresh();

		await cache.DeleteCommand.ExecuteAsync(null);

		Assert.Equal((false, false, ""), (Directory.Exists(cache.Folder), cache.HasCache, cache.Status));
	}

	[Fact]
	public async Task Clones_made_while_generating_can_be_deleted_and_the_data_stays()
	{
		using var panel = new DataPanel();
		panel.CommitCharacter();
		await panel.Model.GenerateFromGitHubCommand.ExecuteAsync(null);
		Assert.True(panel.Model.Cache.HasCache);

		await panel.Model.Cache.DeleteCommand.ExecuteAsync(null);

		Assert.False(panel.Model.Cache.HasCache);
		Assert.False(Directory.Exists(panel.PathOf("clones")));
		Assert.True(File.Exists(panel.Model.OutputPath));
	}

	[Fact]
	public async Task Deleting_a_clones_folder_that_is_a_link_leaves_the_folder_behind_it_alone()
	{
		var kept = Path.Combine(Directory.CreateDirectory(Path.Combine(_folder.Path, "elsewhere")).FullName, "kept");
		await File.WriteAllTextAsync(kept, "x", TestContext.Current.CancellationToken);
		File.SetAttributes(kept, FileAttributes.ReadOnly);
		var cache = Cache();
		Link.ToFolder(cache.Folder, Path.GetDirectoryName(kept)!);

		await cache.DeleteCommand.ExecuteAsync(null);

		Assert.False(Path.Exists(cache.Folder));
		Assert.True(File.GetAttributes(kept).HasFlag(FileAttributes.ReadOnly));
	}

	[Fact]
	public async Task A_delete_that_fails_says_so()
	{
		var cache = Cache();
		await File.WriteAllTextAsync(cache.Folder, "not a folder", TestContext.Current.CancellationToken);

		await cache.DeleteCommand.ExecuteAsync(null);

		Assert.Contains(cache.Folder, cache.Status);
	}

	private RepositoryCacheViewModel Cache() => new() { Folder = Path.Combine(_folder.Path, "clones") };

	private string Fill(int bytes)
	{
		var pack = Path.Combine(_folder.Path, "clones", "owner_repo", "objects", "pack");
		Directory.CreateDirectory(Path.GetDirectoryName(pack)!);
		File.WriteAllBytes(pack, new byte[bytes]);
		return pack;
	}
}
