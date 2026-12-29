using System.Runtime.Versioning;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
[UnsupportedOSPlatform("windows")]
public sealed class RealServerTests
{
	private const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

	[Fact]
	public async Task A_server_program_is_started_asked_and_ended()
	{
		using var machine = WithServer($$"""
			case "$1" in
				--version) echo "xxmi-lsp 1.0.1" ;;
				--stdio)
					head -c 200000 /dev/zero >&2
					case "$(cat)" in *'"exit"'*) ;; *) exit 1 ;; esac
					printf '%s' '{{FakeServer.Initialized(1)}}' | { read -r body; printf 'Content-Length: %s\r\n\r\n%s' "${#body}" "$body"; } ;;
			esac
			""");

		var status = await machine.ServerStatus();
		var check = await machine.CheckServer();

		Assert.Equal(XxmiRelease.Version, status.InstalledVersion);
		Assert.True(check.Working, check.Message.ToString());
	}

	[Fact]
	public async Task A_file_that_is_no_program_gives_a_reason()
	{
		using var machine = WithServer("", UnixFileMode.UserRead);

		var check = await machine.CheckServer();

		Assert.False(check.Working);
		Assert.NotNull(check.Message.Cause);
	}

	[Fact]
	public async Task A_cancelled_check_ends_a_silent_server()
	{
		using var machine = WithServer("exec sleep 60");
		using var cancel = new CancellationTokenSource();
		await cancel.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => machine.Installer.CheckServer(cancel.Token));
	}

	private static Machine WithServer(string script, UnixFileMode mode = Executable)
	{
		if (OperatingSystem.IsWindows())
			Assert.Skip("Windows starts no shell scripts.");

		var machine = new Machine(realPrograms: true);
		Machine.Write(machine.ServerPath, "#!/bin/sh\n" + script);
		File.SetUnixFileMode(machine.ServerPath, mode);

		return machine;
	}
}
