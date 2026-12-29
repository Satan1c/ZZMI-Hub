using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using ZZMI_Hub.Gui.Themes;
using ZZMI_Hub.Gui.ViewModels.Appearance;

namespace ZZMI_Hub.Gui.Desktop.Theming;

internal sealed class ThemeHost(Application app) : IThemeHost
{
	private readonly Dictionary<string, (FileFontCollection Collection, List<string> Families)> _fonts = [];
	private ResourceDictionary? _applied;

	public void Apply(Theme theme)
	{
		var families = FontElements.All.ToDictionary(e => e.Id, e => Family(theme, theme.For(e)));
		var resources = ThemeResources.Build(theme, families);

		if (_applied is not null)
			app.Resources.MergedDictionaries.Remove(_applied);

		app.Resources.MergedDictionaries.Add(resources);
		app.RequestedThemeVariant = theme.IsDark() ? ThemeVariant.Dark : ThemeVariant.Light;
		_applied = resources;
	}

	[ExcludeFromCodeCoverage]
	public void Reveal(string folder)
	{
		if (OperatingSystem.IsWindows())
		{
			Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
			return;
		}

		var start = new ProcessStartInfo(OperatingSystem.IsMacOS() ? "open" : "xdg-open")
		{
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		start.ArgumentList.Add(folder);

		var opener = Process.Start(start)!;
		opener.OutputDataReceived += (_, _) => { };
		opener.ErrorDataReceived += (_, _) => { };
		opener.BeginOutputReadLine();
		opener.BeginErrorReadLine();
	}

	private FontFamily Family(Theme theme, ElementFont font)
	{
		if (font.Family is null)
			return FontManager.Current.DefaultFontFamily;

		var themed = Load(FontsKey(theme), theme.FontFiles);
		return themed is { } loaded && loaded.Families.Any(f => Names(f, font.Family))
			? loaded.Collection.Family(font.Family)
			: new FontFamily(font.Family);
	}

	private static bool Names(string family, string name) =>
		family.Equals(name, StringComparison.OrdinalIgnoreCase) || family.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase);

	internal static string FontsKey(Theme theme) =>
		$"fonts:theme-{theme.Id}-{Key(string.Join('|', theme.FontFiles.Select(Stamp)))}";

	private static string Stamp(string file) =>
		new FileInfo(file) is { Exists: true } info ? $"{file}:{info.Length}:{info.LastWriteTimeUtc.Ticks}" : file;

	private (FileFontCollection Collection, List<string> Families)? Load(string key, IEnumerable<string> files)
	{
		if (_fonts.TryGetValue(key, out var loaded))
			return loaded;

		// Avalonia reads the files of a collection only once, so changed files need a new one with another key.
		var collection = new FileFontCollection(new Uri(key));
		var families = files.Select(collection.Add).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		if (families.Count == 0)
			return null;

		FontManager.Current.AddFontCollection(collection);
		return _fonts[key] = (collection, families);
	}

	private static string Key(string text) =>
		Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..12].ToLowerInvariant();
}
