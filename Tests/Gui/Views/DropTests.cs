using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Gui.Views;

[Trait("Area", "Gui")]
public sealed class DropTests : IDisposable
{
	private static readonly Point Middle = new(600, 400);

	private readonly Hub _hub = new();

	public void Dispose() => _hub.Dispose();

	private static async Task Drop(AppWindow window, params string[] folders)
	{
		var data = new DataTransfer();

		foreach (var folder in folders)
			data.Add(DataTransferItem.CreateFile(await window.View.StorageProvider.TryGetFolderFromPathAsync(folder)));

		Drop(window, data);
	}

	private static void Drop(AppWindow window, IDataTransfer data)
	{
		foreach (var step in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop })
			window.View.DragDrop(Middle, step, data, DragDropEffects.Copy);
	}

	[Fact]
	public Task A_dropped_folder_is_searched_for_nested_mods() => AppWindow.Open(new HubSettings(), async window =>
	{
		_hub.AddMod("Vega", "Red");
		_hub.AddMod("Vega", "Blue");

		await Drop(window, _hub.Mods);
		await window.Model.ResourcesRefresh;

		Assert.Equal(_hub.Mods, window.Model.Path);
		Assert.Equal(["Blue", "Red"], window.Model.Mods.Roots.Single().Children.Select(mod => mod.Name).Order());
	});

	[Fact]
	public Task The_first_of_several_dropped_items_is_opened() => AppWindow.Open(new HubSettings(), async window =>
	{
		var first = Path.GetDirectoryName(_hub.AddMod("Vega"))!;
		var second = Path.GetDirectoryName(_hub.AddMod("Mira"))!;

		await Drop(window, first, second);

		Assert.Equal(first, window.Model.Path);
	});

	[Fact]
	public Task Dropped_text_changes_nothing() => AppWindow.Open(new HubSettings { LastPath = _hub.Mods }, window =>
	{
		var data = new DataTransfer();
		data.Add(DataTransferItem.CreateText("not a folder"));

		Drop(window, data);

		Assert.Equal(_hub.Mods, window.Model.Path);
	});
}
