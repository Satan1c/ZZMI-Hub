using System.Runtime.Versioning;
using System.Security.Cryptography;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Updates;

[Trait("Area", "Updates")]
[UnsupportedOSPlatform("windows")]
public sealed class UpdateKeyScriptTests : IDisposable
{
	private const UnixFileMode OwnerReadsAndWrites = UnixFileMode.UserRead | UnixFileMode.UserWrite;

	private readonly OwnerDesk _desk = new();

	public UpdateKeyScriptTests() => Assert.SkipWhen(OperatingSystem.IsWindows(), "The owner signs on macOS or Linux.");

	public static TheoryData<string, string> Unusable
	{
		get
		{
			using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
			using var secret = ECDsa.Create(ECCurve.NamedCurves.nistP256);

			return new()
			{
				{ "equal", SigningKey.Main.Public },
				{ "of another curve", other.ExportSubjectPublicKeyInfoPem() },
				{ "private", secret.ExportPkcs8PrivateKeyPem() },
				{ "with a private one", SigningKey.Spare.Public + "\n" + secret.ExportPkcs8PrivateKeyPem() },
				{ "empty", "" },
			};
		}
	}

	public void Dispose() => _desk.Dispose();

	private static string[] FilesIn(string folder) => [.. Directory.EnumerateFileSystemEntries(folder).Select(path => Path.GetFileName(path)).Order()];

	private int Check(string main, string? spare)
	{
		Directory.CreateDirectory(_desk.PublicKeys);
		File.WriteAllText(Path.Combine(_desk.PublicKeys, "main.pem"), main);
		if (spare is not null)
			File.WriteAllText(Path.Combine(_desk.PublicKeys, "spare.pem"), spare);

		return _desk.Run(OwnerDesk.CheckKeys).ExitCode;
	}

	[Fact]
	public void Private_keys_are_encrypted_and_stay_outside_the_repository()
	{
		Assert.Equal(0, _desk.Run(OwnerDesk.CreateKeys).ExitCode);

		Assert.Equal(["main-private.pem", "spare-private.pem"], FilesIn(_desk.PrivateKeys));
		Assert.Equal(["main.pem", "spare.pem"], FilesIn(_desk.PublicKeys));
		Assert.Equal(OwnerReadsAndWrites | UnixFileMode.UserExecute, File.GetUnixFileMode(_desk.PrivateKeys));
		Assert.All(Directory.EnumerateFiles(_desk.PrivateKeys), path =>
		{
			Assert.StartsWith("-----BEGIN ENCRYPTED PRIVATE KEY-----", File.ReadAllText(path));
			Assert.Equal(OwnerReadsAndWrites, File.GetUnixFileMode(path));
		});
	}

	[Theory]
	[InlineData("ZZMI-Hub-keys/spare-private.pem")]
	[InlineData("repository/Core/Updates/Keys/main.pem")]
	public void An_existing_key_is_never_overwritten(string existing)
	{
		var home = Path.GetDirectoryName(_desk.PrivateKeys)!;
		var path = Path.Combine(home, existing);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, "key");

		Assert.NotEqual(0, _desk.Run(OwnerDesk.CreateKeys).ExitCode);

		Assert.Equal("key", File.ReadAllText(path));
		Assert.Equal([path], Directory.EnumerateFiles(home, "*.pem", SearchOption.AllDirectories));
	}

	[Fact]
	public void Private_keys_are_not_created_inside_the_repository()
	{
		var link = Path.Combine(Path.GetDirectoryName(_desk.Repository)!, "link");
		Directory.CreateSymbolicLink(link, _desk.Repository);

		Assert.NotEqual(0, _desk.Run(OwnerDesk.CreateKeys, Path.Combine(link, "keys")).ExitCode);

		Assert.Empty(Directory.EnumerateFiles(_desk.Repository, "*.pem", SearchOption.AllDirectories));
	}

	[Fact]
	public void A_release_is_built_with_two_usable_keys() => Assert.Equal(0, Check(SigningKey.Main.Public, SigningKey.Spare.Public));

	[Fact]
	public void No_release_is_built_without_both_keys() => Assert.NotEqual(0, Check(SigningKey.Main.Public, spare: null));

	[Theory]
	[MemberData(nameof(Unusable))]
	public void No_release_is_built_with_a_spare_key_that_is(string problem, string spare) =>
		Assert.True(Check(SigningKey.Main.Public, spare) != 0, problem);
}
