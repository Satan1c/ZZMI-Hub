using System.Text;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal static class ConfigFile
{
	public static string? Read(string path) => OptionalFile.ReadAllTextOrNull(path);

	public static IReadOnlyList<string> Edit(params (string Path, Func<string?, string> Change)[] edits)
	{
		var changed = edits.Select(edit => (edit.Path, Bytes: Encoding.UTF8.GetBytes(Changed(edit.Path, edit.Change)))).ToList();

		foreach (var (path, bytes) in changed)
			ManifestEntryWriter.Save(path, bytes);

		return [.. changed.Select(file => file.Path)];
	}

	private static string Changed(string path, Func<string?, string> change)
	{
		try
		{
			return change(Read(path));
		}
		catch (MessageException exception)
		{
			throw new MessageException(Message.Of(MessageCode.LspConfigRefused, path).Because(exception.Payload));
		}
	}
}
