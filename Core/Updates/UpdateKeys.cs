using System.Security.Cryptography;

namespace ZZMI_Hub.Core.Updates;

public sealed class UpdateKeys(params IReadOnlyList<string> keys)
{
	private static readonly string[] Names = ["Keys/main.pem", "Keys/spare.pem"];

	public static readonly UpdateKeys BuiltIn = new([.. Names.Select(Read).OfType<string>()]);

	public bool AreMissing => keys.Count == 0;

	public bool HaveSigned(byte[] content, byte[] signature) => keys.Any(key => HasSigned(key, content, signature));

	private static bool HasSigned(string key, byte[] content, byte[] signature)
	{
		using var algorithm = ECDsa.Create();
		algorithm.ImportFromPem(key);

		return algorithm.VerifyData(content, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
	}

	private static string? Read(string name)
	{
		using var stream = typeof(UpdateKeys).Assembly.GetManifestResourceStream(name);
		if (stream is null)
			return null;

		using var reader = new StreamReader(stream);

		return reader.ReadToEnd();
	}
}
