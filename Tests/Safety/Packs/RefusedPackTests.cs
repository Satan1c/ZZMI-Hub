using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Tests.Safety.Packs;

[Trait("Area", "Safety")]
public sealed class RefusedPackTests : IDisposable
{
	private const int Megabyte = 1024 * 1024;

	private readonly InstalledPack _pack = new();

	public void Dispose() => _pack.Dispose();

	[Fact]
	public void A_repository_without_commits_is_refused()
	{
		Assert.Equal(UpdateState.Failed, _pack.Check().State);
		AssertRefused();
	}

	[Fact]
	public void A_pack_without_a_manifest_at_its_top_is_refused()
	{
		_pack.Source.Write("inner/manifest.json", InstalledPack.ManifestOf("New")).Commit(DateTimeOffset.UnixEpoch);

		AssertRefused();
	}

	[Fact]
	public void A_pack_with_a_broken_manifest_is_refused()
	{
		_pack.Source.Write("manifest.json", "{ broken").Commit(DateTimeOffset.UnixEpoch);

		AssertRefused();
	}

	[Theory]
	[InlineData("messages.csv", "../../secret.csv")]
	[InlineData("a b;c", "/")]
	[InlineData("inner/link", "../manifest.json")]
	public void A_pack_with_a_link_is_refused(string link, string target)
	{
		_pack.Source.Link(link, target);
		_pack.Publish("New");

		Assert.Contains(link, AssertRefused().Replace('\\', '/'));
	}

	[Fact]
	public void A_pack_of_more_than_256_megabytes_is_refused()
	{
		_pack.Source.Write("0", new byte[16 * Megabyte]);
		foreach (var copy in Enumerable.Range(1, 16))
			_pack.Source.Copy("0", $"{copy}");
		_pack.Publish("New");

		AssertRefused();
	}

	private string AssertRefused()
	{
		var update = _pack.Update();

		Assert.Equal(UpdateState.Failed, update.State);
		Assert.Equal("Old", _pack.Name);
		Assert.Equal([InstalledPack.Id], _pack.Folders);

		return Text.Language.English.Sentence(update.Message);
	}
}
