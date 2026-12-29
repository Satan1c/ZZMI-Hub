using System.Net;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Settings;

namespace ZZMI_Hub.Core.Updates;

public sealed class SignedManifests(UpdateKeys? keys = null)
{
	private readonly UpdateKeys _keys = keys ?? UpdateKeys.BuiltIn;

	public async Task<UpdateManifest> Read(CheckedRelease.TaggedFiles files, CancellationToken cancel = default)
	{
		if (_keys.AreMissing)
			throw new MessageException(MessageCode.UpdateKeysMissing);

		var content = await Attached(files, UpdateManifest.FileName, UpdateManifest.MaxBytes, cancel);
		var signature = await Attached(files, UpdateManifest.SignatureName, UpdateManifest.MaxSignatureBytes, cancel);

		return _keys.HaveSigned(content, signature)
			? UpdateManifest.Parse(content)
			: throw new MessageException(MessageCode.UpdateSignatureWrong, UpdateManifest.FileName);
	}

	public async Task<Func<string, string>> Checksums(CheckedRelease.TaggedFiles files, CancellationToken cancel = default)
	{
		var (tag, manifest) = (files.Tag, await Read(files, cancel));

		return asset => manifest.ChecksumFor(tag, asset);
	}

	private static async Task<byte[]> Attached(CheckedRelease.TaggedFiles files, string name, int maxBytes, CancellationToken cancel)
	{
		try
		{
			return await files.Read(name, maxBytes, cancel);
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
		{
			throw new MessageException(MessageCode.UpdateNotSigned, name);
		}
	}
}
