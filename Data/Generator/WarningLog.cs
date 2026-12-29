namespace ZZMI_Hub.Data.Generator;

internal sealed class WarningLog(IProgress<string>? progress)
{
	private readonly HashSet<string> _reported = [];

	public void Add(string message)
	{
		if (_reported.Add(message))
			progress?.Report($"warning: {message}");
	}
}
