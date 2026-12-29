using System.Reflection;
using ZZMI_Hub.Gui.ViewModels;
using ZZMI_Hub.Gui.ViewModels.LanguageServer;
using ZZMI_Hub.Gui.ViewModels.Main;
using ZZMI_Hub.Tests.Lsp.Support;

namespace ZZMI_Hub.Tests.Gui.Support;

internal static class EditorsPanel
{
	private static readonly FieldInfo Field =
		typeof(MainViewModel).GetField($"<{nameof(MainViewModel.LanguageServer)}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
		?? throw new InvalidOperationException("The window no longer keeps its editors panel in a property of its own.");

	public static MainViewModel WithoutEditors(this MainViewModel window, IPathPicker picker)
	{
		Field.SetValue(window, new LanguageServerViewModel(null, [], picker));

		return window;
	}

	public static MainViewModel WithEditorsOf(this MainViewModel window, Machine machine, IPathPicker picker)
	{
		Field.SetValue(window, new LanguageServerViewModel(machine.Installer, machine.Editors, picker));

		return window;
	}
}
