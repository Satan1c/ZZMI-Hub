namespace ZZMI_Hub.Tests.Cases;

internal static class Regeneration
{
	private const string Variable = "ZZMI_HUB_REGENERATE";

	public static readonly bool IsOn = Read();

	private static bool Read()
	{
		if (Environment.GetEnvironmentVariable(Variable) != "1")
			return false;

		if (Environment.GetEnvironmentVariable("CI") is not null)
			throw new InvalidOperationException($"{Variable} is set in a CI run, which would accept any result.");

		return true;
	}
}
