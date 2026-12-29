using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class NeovimTests
{
	[Theory]
	[InlineData(Platform.Linux, "home/.config/nvim")]
	[InlineData(Platform.MacOs, "home/.config/nvim")]
	[InlineData(Platform.Windows, "local/nvim")]
	public async Task The_set_up_writes_the_servers_file(string os, string folder)
	{
		using var machine = new Machine(os);
		var file = Path.Combine(machine.Folder(), folder, "lsp", "xxmi.lua");

		await SetUp(machine);

		Assert.Equal("return {}", File.ReadAllText(file));
		Assert.True((await machine.Status("neovim")).IsSetUp);
	}

	[Fact]
	public async Task A_file_of_the_user_is_kept_beside_the_new_one()
	{
		using var machine = new Machine();
		var file = Path.Combine(machine.Home, ".config", "nvim", "lsp", "xxmi.lua");
		Machine.Write(file, "-- mine");

		await SetUp(machine);

		Assert.Equal("return {}", File.ReadAllText(file));
		Assert.Equal("-- mine", File.ReadAllText(file + ".back"));
	}

	[Fact]
	public async Task A_file_the_user_deleted_shows_as_not_set_up()
	{
		using var machine = new Machine();
		await SetUp(machine);
		File.Delete(Path.Combine(machine.Home, ".config", "nvim", "lsp", "xxmi.lua"));

		Assert.Equal(PieceKind.Missing, (await machine.Status("neovim")).Client.Kind);
	}

	private static async Task SetUp(Machine machine)
	{
		machine.AddToPath("nvim");
		await machine.InstallRelease();

		Assert.True((await machine.Apply("neovim")).Success);
	}
}
