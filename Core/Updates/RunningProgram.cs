using System.Runtime.InteropServices;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Updates;

public readonly record struct RunningProgram(string? Path, string Runtime, bool IsReleased, string? Update = null)
{
	public const string UpdateVariable = "ZZMI_HUB_UPDATE";

	private const string MacRuntimes = "osx";

	private const string HostedAssemblies = "TRUSTED_PLATFORM_ASSEMBLIES";

	public static readonly RunningProgram Current = new(
		Environment.ProcessPath, RuntimeInformation.RuntimeIdentifier, AppContext.GetData(HostedAssemblies) is null,
		Environment.GetEnvironmentVariable(UpdateVariable));

	public ProgramFiles? Files => IsReleased && Path is { } path ? new ProgramFiles(path) : null;

	public Message? WhyNotReplaceable(UpdateOffer offer)
	{
		if (Files is not { } files)
			return Message.Of(MessageCode.UpdateDevelopmentBuild);

		// The release has only an archive for macOS, and a program must never be replaced with it.
		if (Runtime.StartsWith(MacRuntimes, StringComparison.Ordinal))
			return Message.Of(MessageCode.UpdateAppBundle);
		if (offer.Asset is null)
			return Message.Of(MessageCode.UpdateAssetMissing, Runtime);

		return Folders.IsWritable(files.Folder) ? null : Message.Of(MessageCode.LspFolderNotWritable, files.Folder);
	}
}
