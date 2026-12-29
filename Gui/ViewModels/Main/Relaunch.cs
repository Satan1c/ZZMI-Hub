namespace ZZMI_Hub.Gui.ViewModels.Main;

public static class Relaunch
{
	public static (string Program, IReadOnlyList<string> Args) Command(string? processPath, IReadOnlyList<string> commandLine)
	{
		var program = processPath ?? "ZZMI-Hub";
		var hosted = Path.GetFileNameWithoutExtension(program).Equals("dotnet", StringComparison.OrdinalIgnoreCase);

		// Under the dotnet host, the first argument is the path of the dll, which the new process needs as well.
		return (program, [.. commandLine.Skip(hosted ? 0 : 1)]);
	}
}
