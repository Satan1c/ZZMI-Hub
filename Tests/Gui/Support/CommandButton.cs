using System.Windows.Input;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class CommandButton
{
	public CommandButton(ICommand command)
	{
		IsEnabled = command.CanExecute(null);
		command.CanExecuteChanged += (_, _) => Show(command.CanExecute(null));
	}

	public bool IsEnabled { get; private set; }

	public List<bool> Changes { get; } = [];

	private void Show(bool isEnabled)
	{
		if (isEnabled == IsEnabled)
			return;

		IsEnabled = isEnabled;
		Changes.Add(isEnabled);
	}
}
