using Avalonia.Controls;
using Avalonia.Platform.Storage;
using ZZMI_Hub.Gui.ViewModels;

namespace ZZMI_Hub.Gui.Desktop;

public sealed class StoragePathPicker(TopLevel owner) : IPathPicker
{
	public async Task<string?> PickFolder(string title)
	{
		var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
		return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
	}

	public async Task<string?> PickFile(string title)
	{
		var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title });
		return files.Count > 0 ? files[0].TryGetLocalPath() : null;
	}
}
