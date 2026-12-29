using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Host.Presets;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	public string PresetsFolder { get; init; } = AppFolders.Presets;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SavePresetCommand))]
	public partial string NewPresetName { get; set; } = "";

	[GeneratedRegex("[^a-z0-9_]+")]
	private static partial Regex NotIdRegex();

	private string NewPresetId => NotIdRegex().Replace(NewPresetName.Trim().ToLowerInvariant(), "-").Trim('-');

	[RelayCommand(CanExecute = nameof(CanSavePreset))]
	private void SavePreset()
	{
		var defaults = Selection.Settings().ToDictionary(s => s.Key, s => s.Value ?? "");
		var preset = new ToolPreset(NewPresetId, NewPresetName.Trim(), Selection.SelectedIds, defaults, IsUser: true);
		try
		{
			UserPresets.Save(PresetsFolder, preset);
		}
		catch (Exception exception) when (exception is MessageException or IOException or UnauthorizedAccessException)
		{
			Status = exception.Sentence();
			return;
		}

		ReloadPresets();
		var saved = Message.Of(MessageCode.PresetSaved, preset.Id).Sentence();
		var hint = Message.Of(MessageCode.PresetSavedGuiHint, string.Join(", ", preset.Chain)).Sentence();
		Status = $"{saved} {hint}";
		NewPresetName = "";
	}

	private bool CanSavePreset() => NewPresetId.Length > 0 && Selection.HasSelection;

	private void DeletePreset(ApiPreset preset)
	{
		try
		{
			Status = Message.Of(UserPresets.Delete(PresetsFolder, preset.Id) ? MessageCode.PresetDeleted : MessageCode.PresetNotSaved, preset.Id).Sentence();
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Status = Message.Of(MessageCode.CouldNotDelete, preset.Id).Because(Message.From(exception)).Sentence();
			return;
		}

		ReloadPresets();
	}

	private void ReloadPresets() => Selection.SetPresets(ApiCatalog.From(ToolCatalog.Load(PresetsFolder)).Presets);
}
