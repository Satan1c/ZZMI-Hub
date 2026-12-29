using System.Diagnostics;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace ZZMI_Hub.Gui.Desktop.Theming;

internal sealed class FileFontCollection(Uri key) : FontCollectionBase
{
	public override Uri Key { get; } = key;

	public string? Add(string path)
	{
		try
		{
			using var stream = File.OpenRead(path);
			return TryAddGlyphTypeface(stream, out var typeface) ? typeface.FamilyName : null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			Trace.TraceWarning($"Font not read from {path}: {exception.Message}");
			return null;
		}
	}

	public FontFamily Family(string name) => new($"{Key}#{name}");
}
