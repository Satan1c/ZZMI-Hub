namespace ZZMI_Hub.Core.Mods.Install;

public sealed record InstalledVariable(bool Persistent, bool Locked, string File, int Line, Lazy<IReadOnlyList<string>> Values)
{
	public IReadOnlyList<string> States => Values.Value;
}
