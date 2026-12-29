using ZZMI_Hub.Core.Files;

namespace ZZMI_Hub.Core.Packs;

internal sealed record PackDisk(Action<string, string> Move, Action<string> Delete)
{
	public static readonly PackDisk Real = new(Directory.Move, Folders.DeleteTree);

	public void Discard(string folder)
	{
		if (Directory.Exists(folder))
			Delete(folder);
	}
}
