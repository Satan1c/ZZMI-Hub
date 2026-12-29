namespace ZZMI_Hub.Tests.Project;

[Trait("Area", "Project")]
public sealed class UserFolderTests
{
	[Fact]
	public void Tests_do_not_see_the_home_folder_of_the_user()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows takes it from the account, not from a variable.");

		Assert.StartsWith(AppContext.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
	}
}
