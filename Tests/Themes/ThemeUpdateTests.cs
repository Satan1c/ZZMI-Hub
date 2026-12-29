using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Install;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Themes.Support;

namespace ZZMI_Hub.Tests.Themes;

[Trait("Area", "Themes")]
public sealed class ThemeUpdateTests : IDisposable
{
	private const string Night = "night";
	private const string Old = "#111111";
	private const string New = "#222222";

	private readonly ThemeFolder _folder = new();
	private readonly HostedRepository _repository = new();
	private readonly ThemeUpdates _updates = new(new PackUpdater());

	public void Dispose()
	{
		_repository.Dispose();
		_folder.Dispose();
	}

	private string Git => $"\"git\": \"{_repository.Url}\"";

	private Theme Installed => _folder[Night];

	private PackUpdate Check() => _updates.Check(Installed, TestContext.Current.CancellationToken);

	private PackUpdate Apply() => _updates.Apply(Installed, _folder.Root, TestContext.Current.CancellationToken);

	private void Offer(string id, string members = "") =>
		_repository.Commit(ThemeText.Manifest(id, $"{Git}{members}", ThemeText.Colors(New)), ThemeText.Colors(New));

	[Fact]
	public void Only_themes_with_a_source_can_be_updated()
	{
		_folder.Add("day").Add(Night, Git);

		Assert.Equal([Night], ThemeUpdates.Updatable(_folder.Root).Select(theme => theme.Id));
	}

	[Fact]
	public void An_update_is_offered_and_then_replaces_the_theme()
	{
		_folder.Add(Night, Git, ThemeText.Colors(Old));
		Offer(Night);

		Assert.Equal(UpdateState.Available, Check().State);
		Assert.Equal(UpdateState.Updated, Apply().State);
		Assert.Equal(New, Installed.Text("colors.act"));
		Assert.Equal(UpdateState.UpToDate, Check().State);
	}

	[Theory]
	[InlineData("day", "", MessageCode.IdMismatch)]
	[InlineData(Night, ", \"format\": 2", MessageCode.Unusable)]
	[InlineData(Night, ", \"extends\": \"gone\"", MessageCode.Unusable)]
	public void An_update_that_would_not_work_is_refused_and_the_theme_kept(string id, string members, MessageCode reason)
	{
		_folder.Add(Night, Git, ThemeText.Colors(Old));
		Offer(id, members);

		var update = Apply();

		Assert.Equal((UpdateState.Failed, reason), (update.State, update.Message.Cause!.Code));
		Assert.Equal(Old, Installed.Text("colors.act"));
	}

	[Fact]
	public void An_update_with_a_broken_manifest_is_refused()
	{
		_folder.Add(Night, Git, ThemeText.Colors(Old));
		_repository.Commit(("manifest.json", "{ nope"));

		Assert.Equal(MessageCode.NotValid, Apply().Message.Cause!.Cause!.Code);
		Assert.Equal(Old, Installed.Text("colors.act"));
	}
}
