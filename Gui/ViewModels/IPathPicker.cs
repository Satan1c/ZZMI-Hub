namespace ZZMI_Hub.Gui.ViewModels;

public interface IPathPicker
{
	Task<string?> PickFolder(string title);

	Task<string?> PickFile(string title);
}
