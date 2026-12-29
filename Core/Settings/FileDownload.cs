using System.Security.Cryptography;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Settings;

public readonly record struct DownloadProgress(long Done, long? Total);

internal sealed class FileDownload(TimeSpan stallLimit, IProgress<DownloadProgress>? progress)
{
	private const int BufferSize = 128 * 1024;

	public async Task<string?> Save(HttpContent content, string path, long maxBytes, CancellationToken cancel)
	{
		// Opened before the try: a file that another running copy is writing must not be discarded.
		var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);

		string? checksum = null;

		try
		{
			await using (file)
				checksum = await Copy(content, file, maxBytes, cancel);
		}
		finally
		{
			if (checksum is null)
				AtomicFile.Discard(path);
		}

		return checksum;
	}

	public async Task<byte[]?> Load(HttpContent content, int maxBytes, CancellationToken cancel)
	{
		await using var source = await content.ReadAsStreamAsync(cancel);
		var (buffer, length) = (new byte[maxBytes + 1], 0);

		while (length < buffer.Length && await Read(source, buffer.AsMemory(length), cancel) is > 0 and var read)
			length += read;

		return length > maxBytes ? null : buffer[..length];
	}

	private async Task<string?> Copy(HttpContent content, FileStream file, long maxBytes, CancellationToken cancel)
	{
		using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		await using var source = await content.ReadAsStreamAsync(cancel);
		var (buffer, done) = (new byte[BufferSize], 0L);

		while (await Read(source, buffer, cancel) is > 0 and var read)
		{
			done += read;
			if (done > maxBytes)
				return null;

			hash.AppendData(buffer, 0, read);
			await file.WriteAsync(buffer.AsMemory(0, read), cancel);
			progress?.Report(new DownloadProgress(done, content.Headers.ContentLength));
		}

		// Without this, a power failure after the file was moved into place could leave it empty.
		file.Flush(flushToDisk: true);

		return ReleaseChecksum.Hex(hash.GetHashAndReset());
	}

	private async Task<int> Read(Stream source, Memory<byte> buffer, CancellationToken cancel)
	{
		// The timeout of HttpClient ends with the headers.
		using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		stall.CancelAfter(stallLimit);

		try
		{
			return await source.ReadAsync(buffer, stall.Token);
		}
		catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
		{
			throw new MessageException(MessageCode.DownloadStalled, stallLimit.TotalSeconds);
		}
	}
}
