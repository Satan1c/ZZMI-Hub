using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Updates;

[Trait("Area", "Gui")]
public sealed class UpdateOfferTests : IDisposable
{
	private readonly InstalledApp _app = new();

	public void Dispose() => _app.Dispose();

	[Fact]
	public async Task A_start_offers_a_newer_version_and_installs_nothing()
	{
		_app.Publish();
		var model = _app.Open();

		await model.Start();

		Assert.True(model.IsOffered);
		Assert.Contains(InstalledApp.NewVersion, model.OfferText);
		Assert.True(_app.IsUntouched);
		Assert.DoesNotContain(InstalledApp.AssetUrl, _app.GitHub.Asked);
	}

	[Fact]
	public async Task A_start_asks_nothing_when_the_check_is_turned_off()
	{
		_app.Publish();
		var model = _app.Open();
		model.CheckAtStart = false;

		await model.Start();

		Assert.False(model.IsOffered);
		Assert.Empty(_app.GitHub.Asked);
	}

	[Fact]
	public async Task A_check_that_fails_at_the_start_stays_quiet()
	{
		_app.GitHub.IsDown = true;
		var model = _app.Open();

		await model.Start();

		Assert.NotEmpty(_app.GitHub.Asked);
		Assert.Equal((false, "", ""), (model.IsOffered, model.CheckResult, model.Note));
	}

	[Fact]
	public async Task The_button_says_why_a_check_failed()
	{
		_app.GitHub.IsDown = true;
		var model = _app.Open();

		await model.CheckCommand.ExecuteAsync(null);

		Assert.Contains("could not be reached", model.CheckResult);
	}

	[Fact]
	public async Task The_button_says_when_there_is_nothing_newer()
	{
		_app.Publish("1.0.0");
		var model = _app.Open();

		await model.CheckCommand.ExecuteAsync(null);

		Assert.False(model.IsOffered);
		Assert.Equal(Wording.Of(MessageCode.UpdateUpToDate, "ZZMI-Hub 1.0.0"), model.CheckResult);
	}

	[Fact]
	public async Task Later_hides_the_offer()
	{
		var model = await _app.Offer();

		model.LaterCommand.Execute(null);

		Assert.False(model.IsOffered);
	}

	[Fact]
	public async Task The_page_of_the_new_version_can_be_opened()
	{
		var opened = new List<string>();
		var model = await _app.Offer();
		model.OpenAddress = opened.Add;

		model.OpenPageCommand.Execute(null);

		Assert.Equal(["https://github.com/me/hub/releases/tag/v1.0.1"], opened);
	}

	[Fact]
	public async Task A_program_that_cannot_be_replaced_says_why_and_offers_only_the_page()
	{
		_app.Publish();
		var model = _app.Open(new FakeRestartHost(), isReleased: false);

		await model.Start();

		Assert.Equal((true, false), (model.IsOffered, model.UpdateCommand.CanExecute(null)));
		Assert.Equal(Wording.Of(MessageCode.UpdateDevelopmentBuild), model.Note);
	}
}
