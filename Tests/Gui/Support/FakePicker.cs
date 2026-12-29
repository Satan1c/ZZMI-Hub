using ZZMI_Hub.Gui.ViewModels;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class FakePicker : IPathPicker
{
	public Queue<string> Folders { get; } = new();

	public Queue<string> Files { get; } = new();

	public Task<string?> PickFolder(string title) => Task.FromResult(Folders.TryDequeue(out var folder) ? folder : null);

	public Task<string?> PickFile(string title) => Task.FromResult(Files.TryDequeue(out var file) ? file : null);
}
