using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Gui.ViewModels.Wording;

namespace ZZMI_Hub.Gui.ViewModels.Data;

public sealed partial class RepositoryCacheViewModel : ObservableObject
{
	private const int UnitStep = 1024;
	private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

	public string Folder { get; init; } = GitHubCheckout.DefaultCacheRoot;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasCache))]
	public partial string Size { get; private set; } = "";

	public bool HasCache => Size.Length > 0;

	[ObservableProperty]
	public partial string Status { get; private set; } = "";

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
	public partial bool IsLocked { get; set; }

	[ObservableProperty]
	public partial bool IsDeleting { get; private set; }

	public async Task Refresh() => Size = await Task.Run(Measure);

	[RelayCommand(CanExecute = nameof(CanDelete))]
	private async Task Delete()
	{
		IsDeleting = true;

		try
		{
			await Task.Run(() => Folders.DeleteTree(Folder));
			Status = "";
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Status = Message.Of(MessageCode.CouldNotDelete, Folder).Because(Message.From(exception)).Sentence();
		}
		finally
		{
			IsDeleting = false;
		}

		await Refresh();
	}

	private bool CanDelete() => !IsLocked;

	private string Measure()
	{
		if (!Directory.Exists(Folder))
			return "";

		try
		{
			// The default options skip hidden folders, but a clone without a work tree is only a hidden .git folder.
			var options = new EnumerationOptions
			{
				RecurseSubdirectories = true,
				IgnoreInaccessible = true,
				AttributesToSkip = FileAttributes.ReparsePoint,
			};
			var bytes = new DirectoryInfo(Folder).EnumerateFiles("*", options).Sum(file => file.Length);
			return bytes == 0 ? "" : Format(bytes);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Could not measure {Folder}: {exception.Message}");
			return "";
		}
	}

	private static string Format(long bytes)
	{
		var unit = 0;
		var size = (double)bytes;
		for (; size >= UnitStep && unit < Units.Length - 1; unit++)
			size /= UnitStep;

		return unit == 0 ? $"{bytes} B" : $"{size.ToString("0.0", CultureInfo.InvariantCulture)} {Units[unit]}";
	}
}
