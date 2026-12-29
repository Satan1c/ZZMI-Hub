using System.ComponentModel;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels;

public static class FolderReveal
{
	public static string? Create(Action<string> reveal, string folder)
	{
		try
		{
			Directory.CreateDirectory(folder);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return Message.Of(MessageCode.CouldNotWrite, folder).Because(Message.From(exception)).Sentence();
		}

		return Try(reveal, folder);
	}

	public static string? Try(Action<string> reveal, string folder, string opener = "the file manager")
	{
		try
		{
			reveal(folder);
			return null;
		}
		catch (Win32Exception exception)
		{
			return Message.Of(MessageCode.CouldNotStart, opener).Because(Message.From(exception)).Sentence();
		}
	}
}
