using System.Text;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Updates;

public sealed partial class UpdateManifest
{
	public const string FileName = "ZZMI-Hub-update.txt";
	public const string SignatureName = FileName + ".sig";
	public const int MaxBytes = 64 * 1024;
	public const int MaxSignatureBytes = 256;

	private readonly string _tag;
	private readonly IReadOnlyList<(string Checksum, string Name)> _files;

	private UpdateManifest(Match match)
	{
		_tag = match.Groups["tag"].Value;
		_files = [.. match.Groups["checksum"].Captures.Zip(match.Groups["name"].Captures, (checksum, name) => (checksum.Value, name.Value))];
	}

	public static UpdateManifest Parse(byte[] content) =>
		Format().Match(Encoding.Latin1.GetString(content)) is { Success: true } match
			? new UpdateManifest(match)
			: throw new MessageException(MessageCode.UpdateManifestUnreadable, FileName);

	public string ChecksumFor(UpdateOffer offer, string running)
	{
		var checksum = ChecksumFor(offer.Tag, offer.Asset ?? "");

		return ReleaseVersion.IsNewer(_tag, running) ? checksum : throw new MessageException(MessageCode.UpdateNotNewer, _tag, running);
	}

	public string ChecksumFor(string? tag, string asset)
	{
		if (_tag != tag)
			throw new MessageException(MessageCode.UpdateSignedForOther, _tag, tag);

		return _files.Where(file => file.Name == asset).ToArray() is [var listed]
			? listed.Checksum
			: throw new MessageException(MessageCode.UpdateFileNotSigned, asset, FileName);
	}

	[GeneratedRegex(@"\AZZMI-Hub (?<tag>v[0-9.]+)\n(?:(?<checksum>[0-9a-f]{64})  (?<name>[A-Za-z0-9._-]+)\n)+\z")]
	private static partial Regex Format();
}
