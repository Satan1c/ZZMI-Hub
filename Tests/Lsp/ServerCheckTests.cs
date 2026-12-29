using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Lsp;

[Trait("Area", "Lsp")]
public sealed class ServerCheckTests
{
	private const string Notification = """{"jsonrpc":"2.0","method":"window/logMessage","params":{"type":3,"message":"Loading · ready"}}""";
	private static readonly string Good = FakeServer.Frame(FakeServer.Initialized(1));

	public static TheoryData<string> Working =>
	[
		Good,
		FakeServer.Frame(FakeServer.Initialized(1), "content-length"),
		"Content-Type: application/vscode-jsonrpc; charset=utf-8\r\n" + Good,
		FakeServer.Frame(Notification) + Good,
		Good + "Content-Length: 500\r\n\r\n{",
	];

	public static TheoryData<string> Broken =>
	[
		"",
		"Usage: xxmi-lsp [options]",
		FakeServer.Initialized(1),
		Good[..^10],
		FakeServer.Frame("{ not json"),
		FakeServer.Frame("[]"),
		FakeServer.Frame(FakeServer.Initialized(2)),
		FakeServer.Frame("""{"jsonrpc":"2.0","id":1,"result":null}"""),
		FakeServer.Frame("""{"jsonrpc":"2.0","id":1,"error":{"code":-32603,"message":"Internal error"}}"""),
	];

	[Fact]
	public async Task A_server_that_talks_to_an_editor_works()
	{
		using var machine = new Machine();
		await machine.InstallRelease();

		var check = await machine.CheckServer();

		Assert.True(check.Working, check.Message.ToString());
	}

	[Theory]
	[MemberData(nameof(Working))]
	public async Task Any_valid_answer_to_the_editor_counts(string output)
	{
		using var machine = await Answering(new ProgramAnswer(0, output));

		Assert.True((await machine.CheckServer()).Working);
	}

	[Theory]
	[MemberData(nameof(Broken))]
	public async Task A_server_that_answers_anything_else_does_not_work(string output)
	{
		using var machine = await Answering(new ProgramAnswer(0, output));

		Assert.False((await machine.CheckServer()).Working);
	}

	[Fact]
	public async Task A_server_that_fails_gives_its_own_reason()
	{
		using var machine = await Answering(new ProgramAnswer(127, Error: "libssl.so.3 not found"));

		var check = await machine.CheckServer();

		Assert.False(check.Working);
		Assert.Equal(["libssl.so.3 not found"], check.Message.Cause!.Args);
	}

	private static async Task<Machine> Answering(ProgramAnswer answer)
	{
		var machine = new Machine();
		await machine.InstallRelease();
		machine.Server = (_, _) => answer;

		return machine;
	}
}
