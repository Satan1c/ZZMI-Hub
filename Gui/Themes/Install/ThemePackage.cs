using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Layers;

namespace ZZMI_Hub.Gui.Themes.Install;

public static class ThemePackage
{
	private const long MaxBytes = 64L * 1024 * 1024;
	private const int MaxEntries = 512;

	public static Theme Install(Stream zip, string name, string themesFolder)
	{
		using var archive = Open(zip);
		var files = archive.Entries.Where(e => !e.FullName.EndsWith('/')).ToList();
		if (files.Count > MaxEntries)
			throw new MessageException(MessageCode.TooManyFiles, name, MaxEntries);
		if (files.Sum(e => e.Length) > MaxBytes)
			throw new MessageException(MessageCode.TooLarge, name, MaxBytes / 1024 / 1024);

		var manifest = files
			.Where(e => e.Name == ThemeManifest.FileName && e.FullName.Count(c => c == '/') <= 1)
			.OrderBy(e => e.FullName.Length)
			.FirstOrDefault() ?? throw new MessageException(MessageCode.PathMissing, ThemeManifest.FileName);

		var root = manifest.FullName[..^manifest.Name.Length];
		var id = Read(manifest).Id;
		var target = Path.GetFullPath(Path.Combine(themesFolder, id));
		var staging = target + ".installing";

		try
		{
			Extract(files.Where(e => e.FullName.StartsWith(root, StringComparison.Ordinal)), root, staging);
			Check(staging, id);
			Replace(staging, target, Directory.Move);
		}
		catch (Exception exception)
		{
			Discard(staging);

			if (exception is AggregateException)
				throw new IOException(exception.Message, exception);

			throw;
		}

		return InstalledThemes.List(themesFolder).Themes.Single(t => t.Id == id);
	}

	private static ZipArchive Open(Stream zip)
	{
		try
		{
			return new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true);
		}
		catch (InvalidDataException exception)
		{
			throw new MessageException(Message.Of(MessageCode.ThemeNotAZip).Because(Message.From(exception)));
		}
	}

	private static ThemeManifest Read(ZipArchiveEntry entry)
	{
		using var reader = new StreamReader(entry.Open());
		ThemeManifest manifest;
		try
		{
			manifest = InstalledThemes.ParseManifest(reader.ReadToEnd());
		}
		catch (JsonException exception)
		{
			throw new MessageException(ThemeProblems.Unread(ThemeManifest.FileName, exception));
		}

		if (!InstalledThemes.IsValidId(manifest.Id))
			throw new MessageException(MessageCode.ThemeIdInvalid, manifest.Id);
		if (ThemeProblems.UnsupportedFormat(manifest.Format) is { } unsupported)
			throw new MessageException(unsupported);

		return manifest;
	}

	private static void Extract(IEnumerable<ZipArchiveEntry> entries, string root, string target)
	{
		if (Directory.Exists(target))
			Directory.Delete(target, recursive: true);

		var prefix = Path.GetFullPath(target) + Path.DirectorySeparatorChar;
		var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
		foreach (var entry in entries)
		{
			var path = Path.GetFullPath(Path.Combine(target, entry.FullName[root.Length..]));
			if (!path.StartsWith(prefix, comparison))
				throw new MessageException(MessageCode.ThemeFileOutside, entry.FullName);

			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			entry.ExtractToFile(path, overwrite: true);
		}
	}

	private static void Check(string staging, string id)
	{
		if (InstalledThemes.Load(staging, id).Problem is { } problem)
			throw new MessageException(problem);
	}

	private static void Discard(string staging)
	{
		try
		{
			if (Directory.Exists(staging))
				Directory.Delete(staging, recursive: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// Ignored: an exception here would hide the reason why the installation failed.
			Trace.TraceWarning($"Could not delete {staging}: {exception.Message}");
		}
	}

	private static void Restore(string backup, string target, Exception failure, Action<string, string> move)
	{
		try
		{
			move(backup, target);
		}
		catch (Exception restoreFailure) when (restoreFailure is IOException or UnauthorizedAccessException)
		{
			throw new AggregateException(failure, restoreFailure);
		}
	}

	internal static void Replace(string staging, string target, Action<string, string> move)
	{
		var backup = target + ".replaced";
		var hadOld = Directory.Exists(target);

		// If only the backup exists, it is the last copy of the theme and must not be deleted.
		if (hadOld && Directory.Exists(backup))
			Directory.Delete(backup, recursive: true);

		if (hadOld)
			move(target, backup);

		try
		{
			move(staging, target);
		}
		catch (Exception failure)
		{
			if (hadOld)
				Restore(backup, target, failure, move);

			throw;
		}

		if (hadOld)
			Directory.Delete(backup, recursive: true);
	}
}
