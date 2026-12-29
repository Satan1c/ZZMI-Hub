using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Data;

[Trait("Area", "Gui")]
public sealed class TokenTests : IDisposable
{
	private const string FromSystem = "system-token";

	private readonly HubSettings _settings = new();
	private readonly FakeGitHub _gitHub = new();

	public void Dispose() => _gitHub.Dispose();

	[Fact]
	public void The_token_of_the_system_is_used_and_never_saved()
	{
		var box = Box(FromSystem);

		Assert.Equal((FromSystem, FromSystem, null), (box.Text, box.Current(), _settings.GitHubToken));

		_settings.GitHubToken = "old";
		Box(FromSystem).Text = FromSystem;
		Assert.Null(_settings.GitHubToken);
	}

	[Fact]
	public void A_pasted_token_wins_until_the_box_is_cleared()
	{
		var box = Box(FromSystem);

		box.Text = " pasted ";
		Assert.Equal(("pasted", "pasted"), (box.Current(), _settings.GitHubToken));

		box.Text = "";
		Assert.Equal((FromSystem, null), (box.Current(), _settings.GitHubToken));
	}

	[Fact]
	public void The_token_is_masked_until_it_is_shown()
	{
		var box = Box(FromSystem);
		Assert.NotEqual('\0', box.MaskChar);

		box.ToggleShownCommand.Execute(null);

		Assert.Equal('\0', box.MaskChar);
	}

	[Theory]
	[InlineData(HttpStatusCode.OK, MessageCode.TokenWorks)]
	[InlineData(HttpStatusCode.Unauthorized, MessageCode.TokenRejected)]
	[InlineData(HttpStatusCode.TooManyRequests, MessageCode.TokenRateLimited)]
	[InlineData(HttpStatusCode.BadGateway, MessageCode.TokenUnreachable)]
	public async Task The_check_says_what_GitHub_answered(HttpStatusCode answer, MessageCode expected)
	{
		_gitHub.Refusal = answer;
		var box = Box(FromSystem);

		await box.CheckCommand.ExecuteAsync(null);

		Assert.Equal(Words.Of(Message.Of(expected)), box.Status);
	}

	[Fact]
	public async Task A_token_without_access_names_the_repository()
	{
		var box = Box(FromSystem);

		await box.CheckCommand.ExecuteAsync(null);

		Assert.Contains(_settings.AppRepository, box.Status);
	}

	[Fact]
	public async Task Without_a_token_there_is_nothing_to_check()
	{
		var box = Box(null);

		await box.CheckCommand.ExecuteAsync(null);

		Assert.Equal(Words.Of(Message.Of(MessageCode.TokenNotSet)), box.Status);
		Assert.Empty(_gitHub.Asked);
	}

	[Fact]
	public async Task An_answer_about_a_token_edited_meanwhile_is_dropped()
	{
		var box = Box(FromSystem);
		_gitHub.BeforeAnswer = () =>
		{
			box.Text = "newer";
			return Task.CompletedTask;
		};

		await box.CheckCommand.ExecuteAsync(null);

		Assert.Equal(("", false), (box.Status, box.IsChecking));
	}

	private GitHubTokenViewModel Box(string? system) => new(_settings, name => name == "GH_TOKEN" ? system : null) { Client = _gitHub.Client };
}
