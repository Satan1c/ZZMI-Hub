using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Avalonia;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Gui.Desktop.Natives;

namespace ZZMI_Hub.Gui.Desktop;

[ExcludeFromCodeCoverage]
internal static class Program
{
	[STAThread]
	public static int Main(string[] args)
	{
		var unpacked = PackedLibraries.Unpack(PackedLibraries.In(typeof(Program).Assembly), Path.Combine(AppFolders.Cache, "native"));
		var builder = BuildAvaloniaApp();
		if (unpacked.Count > 0)
			builder = UseUnpacked(builder, unpacked);

		return builder.StartWithClassicDesktopLifetime(args);
	}

	public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
		.UsePlatformDetect()
		.LogToTrace();

	private static AppBuilder UseUnpacked(AppBuilder builder, Dictionary<string, string> unpacked)
	{
		// Windows finds ANGLE by its name once the library is loaded.
		foreach (var path in unpacked.Values)
			NativeLibrary.Load(path);

		DllImportResolver resolve = (name, _, _) => PackedLibraries.Find(unpacked, name) is { } path ? NativeLibrary.Load(path) : IntPtr.Zero;
		NativeLibrary.SetDllImportResolver(typeof(SkiaSharp.SKObject).Assembly, resolve);
		NativeLibrary.SetDllImportResolver(typeof(HarfBuzzSharp.NativeObject).Assembly, resolve);

		return PackedLibraries.Find(unpacked, "libAvaloniaNative") is { } avalonia
			? builder.With(new AvaloniaNativePlatformOptions { AvaloniaNativeLibraryPath = avalonia })
			: builder;
	}
}
