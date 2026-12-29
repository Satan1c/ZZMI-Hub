using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Lsp.Setup;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class ServerStatusTests
{
	[Fact]
	public async Task Without_a_server_the_status_says_it_is_missing_and_starts_nothing()
	{
		using var machine = new Machine();

		var status = await machine.ServerStatus();

		Assert.False(status.Installed);
		Assert.Contains(MessageCode.LspServerMissing, Codes(status));
		Assert.Empty(machine.Runs);
	}

	[Fact]
	public async Task The_installed_version_is_shown_without_a_request()
	{
		using var machine = new Machine();
		Machine.Write(machine.ServerPath, "xxmi-lsp 1.2.3-beta.1+7 (linux)");

		var status = await machine.ServerStatus();

		Assert.Equal("1.2.3-beta.1+7", status.InstalledVersion);
		Assert.Contains(MessageCode.LspServerInstalled, Codes(status));
		Assert.Empty(machine.Web.Asked);
	}

	[Fact]
	public async Task A_server_that_does_not_run_has_an_unknown_version()
	{
		using var machine = new Machine { Server = (_, _) => new ProgramAnswer(1, "9.9.9") };
		Machine.Write(machine.ServerPath, "");

		var status = await machine.ServerStatus();

		Assert.Null(status.InstalledVersion);
		Assert.Contains(MessageCode.LspServerVersionUnknown, Codes(status));
	}

	[Theory]
	[InlineData(XxmiRelease.Version, MessageCode.LspUpToDate)]
	[InlineData(XxmiRelease.Newer, MessageCode.LspUpdateAvailable)]
	public async Task A_check_tells_whether_an_update_is_there(string latest, MessageCode expected)
	{
		using var machine = new Machine();
		await machine.InstallRelease();
		machine.Publish(latest);

		var status = await machine.ServerStatus(checkLatest: true);

		Assert.Equal(latest, status.LatestVersion);
		Assert.Contains(expected, Codes(status));
	}

	[Fact]
	public async Task A_check_without_a_connection_keeps_the_installed_version_and_gives_the_reason()
	{
		using var machine = new Machine();
		await machine.InstallRelease();
		machine.Web.IsDown = true;

		var status = await machine.ServerStatus(checkLatest: true);

		Assert.Equal(XxmiRelease.Version, status.InstalledVersion);
		Assert.Contains(LspMessages.Status(status), line => line is { Level: LspLevel.Warning, Message: { Code: MessageCode.LspLatestFailed, Cause: not null } });
	}

	[Fact]
	public async Task The_status_tells_whether_the_programs_are_on_the_path()
	{
		using var machine = new Machine();
		var before = await machine.ServerStatus();
		Environment.SetEnvironmentVariable(
			"PATH", Environment.GetEnvironmentVariable("PATH") + Path.PathSeparator + Path.GetDirectoryName(machine.ServerPath) + "/");

		var after = await machine.ServerStatus();

		Assert.False(before.OnPath);
		Assert.Equal(!OperatingSystem.IsWindows(), after.OnPath);
	}

	private static IEnumerable<MessageCode> Codes(Status status) => LspMessages.Status(status).Select(line => line.Message.Code);
}
