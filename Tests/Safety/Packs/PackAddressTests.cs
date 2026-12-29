using System.Net;
using System.Net.Sockets;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Safety.Packs;

[Trait("Area", "Safety")]
public sealed class PackAddressTests
{
	[Theory]
	[InlineData("https://github.com/me/pack.git")]
	[InlineData("https://gitlab.example.org/group/sub/pack.GIT")]
	[InlineData("ssh://git@host:2222/pack.git")]
	[InlineData("git@host.example:me/pack.git")]
	[InlineData("file:///srv/pack.git")]
	public void A_pack_can_be_updated_from_a_git_address(string address)
	{
		using var pack = new InstalledPack(address);

		Assert.Equal([InstalledPack.Id], LanguageUpdates.Updatable(pack.Folder).Select(language => language.Id));
	}

	[Theory]
	[InlineData("https://github.com/me/pack")]
	[InlineData("http://host/pack.git")]
	[InlineData("git://host/pack.git")]
	[InlineData("/srv/pack.git")]
	[InlineData("C:/srv/pack.git")]
	[InlineData("host:pack.git")]
	[InlineData("-uhost@x:pack.git")]
	[InlineData("git@host:")]
	[InlineData("ext::sh -c touch% /tmp/x.git")]
	public void Another_address_is_named_and_never_opened(string address)
	{
		using var pack = new InstalledPack(address);

		var problem = Assert.Single(Languages.List(pack.Folder).Problems);

		Assert.Contains(address, Language.English.Sentence(problem));
		Assert.Equal(UpdateState.NoSource, pack.Check().State);
		Assert.Equal(UpdateState.NoSource, pack.Update().State);
	}

	[Fact]
	public void A_pack_without_an_address_is_used_as_it_is()
	{
		using var pack = new InstalledPack(git: "");

		Assert.Empty(Languages.List(pack.Folder).Problems);
		Assert.Equal(UpdateState.NoSource, pack.Check().State);
	}

	[Fact]
	public void A_failure_does_not_show_the_password_in_the_address()
	{
		using var pack = new InstalledPack("https://user:secret@127.0.0.1:1/pack.git");

		var check = pack.Check();

		Assert.Equal(UpdateState.Failed, check.State);
		Assert.Contains("127.0.0.1", Language.English.Sentence(check.Message));
		Assert.DoesNotContain("secret", Language.English.Sentence(check.Message));
	}

	[Fact]
	public async Task Cancelling_ends_a_git_that_waits_for_its_server()
	{
		using var server = new TcpListener(IPAddress.Loopback, 0);
		server.Start();
		using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var url = $"http://{server.LocalEndpoint}/pack.git";
		var check = Task.Run(() => new PackUpdater().Check("pack", url, "pack", cancel.Token), CancellationToken.None);

		using var connection = await server.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
		await cancel.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check);
		await AssertClosed(connection);
	}

	private static async Task AssertClosed(TcpClient connection)
	{
		try
		{
			await connection.GetStream().CopyToAsync(Stream.Null, TestContext.Current.CancellationToken);
		}
		catch (IOException)
		{
			// Ignored: a helper that is killed during its request resets the connection.
		}
	}
}
