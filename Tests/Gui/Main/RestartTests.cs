using System.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Main;

[Trait("Area", "Gui")]
public sealed class RestartTests : IDisposable
{
	private readonly Hub _hub = new();

	public void Dispose() => _hub.Dispose();

	private static readonly Message Language = Message.Of(MessageCode.RestartForLanguage);
	private static readonly Message Another = Message.Of(MessageCode.NothingToDo, "x");

	[Fact]
	public void The_banner_shows_until_it_is_put_off()
	{
		_hub.Model.RequireRestart(Language);
		Assert.True(_hub.Model.ShowRestart);

		_hub.Model.RestartLaterCommand.Execute(null);
		_hub.Model.RequireRestart(Language);

		Assert.False(_hub.Model.ShowRestart);
	}

	[Fact]
	public void A_new_reason_brings_a_banner_that_was_put_off_back()
	{
		_hub.Model.RequireRestart(Language);
		_hub.Model.RestartLaterCommand.Execute(null);

		_hub.Model.RequireRestart(Another);

		Assert.True(_hub.Model.ShowRestart);
	}

	[Fact]
	public void The_banner_goes_once_no_reason_is_left()
	{
		_hub.Model.RequireRestart(Language);
		_hub.Model.RequireRestart(Another);

		_hub.Model.WithdrawRestart(Language);
		Assert.True(_hub.Model.ShowRestart);

		_hub.Model.WithdrawRestart(Another);
		Assert.False(_hub.Model.ShowRestart);
	}

	[Fact]
	public void Restarting_saves_first_and_quits_last()
	{
		var host = new FakeRestartHost();
		_hub.Model.RestartHost = host;

		_hub.Model.RestartNowCommand.Execute(null);

		Assert.Equal(["save", "start", "quit"], host.Calls);
	}

	[Fact]
	public void A_restart_that_cannot_start_keeps_the_app_open_and_says_why()
	{
		var host = new FakeRestartHost(new Win32Exception("no such file"));
		_hub.Model.RestartHost = host;

		_hub.Model.RestartNowCommand.Execute(null);

		Assert.DoesNotContain("quit", host.Calls);
		Assert.Contains("no such file", _hub.Model.Status);
	}

	[Theory]
	[InlineData("/usr/bin/dotnet", new[] { "app.dll", "mods" }, new[] { "app.dll", "mods" })]
	[InlineData("/app/ZZMI-Hub-GUI", new[] { "/app/ZZMI-Hub-GUI", "mods" }, new[] { "mods" })]
	public void The_new_copy_gets_the_arguments_of_this_one(string program, string[] commandLine, string[] expected)
	{
		Assert.Equal(expected, Relaunch.Command(program, commandLine).Args);
	}
}
