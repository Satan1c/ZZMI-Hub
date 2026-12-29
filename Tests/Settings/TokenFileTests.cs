using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Settings;

[Trait("Area", "Settings")]
public sealed class TokenFileTests : IDisposable
{
	private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

	private readonly TempFolder _folder = new();
	private readonly SettingsStore _store;

	public TokenFileTests() => _store = new SettingsStore(Path.Combine(_folder.Path, "settings.json"));

	public void Dispose() => _folder.Dispose();

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	[UnsupportedOSPlatform("windows")]
	public void Only_the_owner_may_read_a_file_with_a_token(bool others)
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has access lists instead of modes.");
		if (others)
			ShareWithEveryone();

		_store.Save(new HubSettings { GitHubToken = "token" });

		Assert.Equal(OwnerOnly, File.GetUnixFileMode(_store.Path));
		Assert.Equal("token", _store.Load().GitHubToken);
	}

	[Fact]
	[SupportedOSPlatform("windows")]
	public void Only_the_current_user_is_on_the_access_list_of_a_file_with_a_token()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has access lists.");

		_store.Save(new HubSettings { GitHubToken = "token" });

		var rules = new FileInfo(_store.Path).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));
		var rule = Assert.Single(rules.Cast<FileSystemAccessRule>());
		Assert.Equal(WindowsIdentity.GetCurrent().User, rule.IdentityReference);
	}

	[UnsupportedOSPlatform("windows")]
	private void ShareWithEveryone()
	{
		File.WriteAllText(_store.Path, "{}");
		File.SetUnixFileMode(_store.Path, OwnerOnly | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
	}
}
