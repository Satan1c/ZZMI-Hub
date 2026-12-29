using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Data.Glow;

internal sealed class CachedSlotFix(HttpClient client)
{
	public const string Url = "https://raw.githubusercontent.com/Satan1c/ZZMI-Package/main/ZZMI/Core/ZZMI/Libraries/SlotFix/SlotFix.ini";
	private const int MaxBytes = 4 * 1024 * 1024;

	private static string Path => System.IO.Path.Combine(AppFolders.Cache, "slotfix", "SlotFix.ini");

	public async Task<IniDocument?> Get(bool refresh, CancellationToken cancel = default)
	{
		if (!AppFolders.KeepsDownloads)
			return null;

		var cached = Cached();

		return refresh || cached is null ? await Download(cancel) ?? cached : cached;
	}

	private static IniDocument? Cached()
	{
		try
		{
			var ini = File.Exists(Path) ? IniDocument.Load(Path) : null;

			return ini is not null && Parser.HasGlowSection(ini) ? ini : null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MessageException)
		{
			// Ignored: a cached file that cannot be read is downloaded again.
			return null;
		}
	}

	private async Task<IniDocument?> Download(CancellationToken cancel)
	{
		try
		{
			var bytes = await client.GetByteArrayAsync(Url, cancel);
			var ini = bytes.Length <= MaxBytes ? IniDocument.Parse(IniDocument.Decode(bytes, out _)) : null;
			if (ini is null || !Parser.HasGlowSection(ini))
				return null;

			Store(bytes);
			return ini;
		}
		catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException
			or TaskCanceledException or MessageException)
		{
			return null;
		}
	}

	private static void Store(byte[] bytes)
	{
		Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
		var partial = Path + ".part";
		File.WriteAllBytes(partial, bytes);
		File.Move(partial, Path, overwrite: true);
	}
}
