using System.Text;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Lsp.Json;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal sealed class ManifestEntryWriter(HttpClient client, string zipRoot, string? serverPath)
{
	public async Task<string> Write(ManifestFile file, string rootFolder, CancellationToken cancel)
	{
		var target = SafePath.Join(rootFolder, file.Target);
		var bytes = await Content(file, cancel);
		if (file.Sha256 is not null && ReleaseChecksum.Of(bytes) != file.Sha256)
			throw new MessageException(MessageCode.LspChecksumMismatch, file.Source ?? file.Url);

		Save(target, file.MergeJson ? Merged(target, bytes) : bytes);

		return target;
	}

	private async Task<byte[]> Content(ManifestFile file, CancellationToken cancel)
	{
		if (file.Source is not null)
			return await File.ReadAllBytesAsync(SafePath.Join(zipRoot, file.Source), cancel);

		var url = new Uri(file.Url!);
		return url.Scheme == Uri.UriSchemeHttps
			? await client.GetByteArrayAsync(url, cancel)
			: throw new MessageException(MessageCode.LspNotHttps, url);
	}

	private byte[] Merged(string target, byte[] ours)
	{
		var existing = ConfigFile.Read(target);

		return Encoding.UTF8.GetBytes(JsonMerge.Merge(existing, Encoding.UTF8.GetString(ours), serverPath));
	}

	public static void Save(string target, byte[] bytes)
	{
		if (File.Exists(target))
		{
			if (File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
				return;

			if (!File.Exists(target + ".back"))
				File.Copy(target, target + ".back");
		}

		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		File.WriteAllBytes(target + ".tmp", bytes);
		File.Move(target + ".tmp", target, overwrite: true);
	}
}
