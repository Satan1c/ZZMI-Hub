using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.SlotFix.Glow;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class TextureBlocks
{
	public static void Run(SlotRun run)
	{
		ReportUnchecked(run);

		foreach (var section in TextureBlock.Sections(run.Ini))
		{
			if (run.ChecksFiles)
				FileSlots.Apply(run, TextureBlock.Of(section)!);

			if (run.Options.Force)
				GlowTextures.Apply(run, TextureBlock.Of(section)!);
		}
	}

	private static void ReportUnchecked(SlotRun run)
	{
		if (!run.ChecksFiles && TextureBlock.Sections(run.Ini).Any(section => TextureBlock.Of(section)!.Main.Any()))
			run.Info(MessageCode.TextureFilesNotChecked);
	}
}
