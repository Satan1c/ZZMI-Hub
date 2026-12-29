using System.Security.Cryptography;
using System.Text;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Core.Updates;

namespace ZZMI_Hub.Tests.App;

internal sealed class SigningKey
{
	private readonly string _private;

	public SigningKey()
	{
		using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
		(_private, Public) = (key.ExportPkcs8PrivateKeyPem(), key.ExportSubjectPublicKeyInfoPem());
	}

	public static readonly SigningKey Main = new();

	public static readonly SigningKey Spare = new();

	public static readonly UpdateKeys Known = new(Main.Public, Spare.Public);

	public string Public { get; }

	public static byte[] Manifest(string tag, params (string Name, byte[] Content)[] files) =>
		Encoding.UTF8.GetBytes($"ZZMI-Hub {tag}\n" + string.Concat(files.Select(file => $"{ReleaseChecksum.Of(file.Content)}  {file.Name}\n")));

	public byte[] Sign(byte[] content)
	{
		using var key = ECDsa.Create();
		key.ImportFromPem(_private);

		return key.SignData(content, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
	}

	public (string Name, byte[] Content)[] Signed(byte[] manifest) =>
		[(UpdateManifest.FileName, manifest), (UpdateManifest.SignatureName, Sign(manifest))];
}
