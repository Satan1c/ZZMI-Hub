using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.SlotFix.Lines;
using ZZMI_Hub.Tools.SlotFix.NormalMaps;
using ZZMI_Hub.Tools.SlotFix.Overrides;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix;

internal static class SlotPasses
{
	public static readonly IReadOnlyList<SlotPass> Ordered =
	[
		new(c => MisnamedPairs.Run(c.Run)),
		new(c => c.ReadComponents(), When: WithFingerprint),
		new(c => RabbitFxSlots.Run(c.Run), When: RabbitFxOn),
		new(c => c.Run.Info(MessageCode.TexturesSkipped), When: WithoutFingerprint),
		new(c => c.PlaceGlow(c.Run, c.Components), When: WithFingerprint),
		new(c => TextureConversion.Run(c.Run, c.Matched, c.Components), When: WithFingerprint),
		new(c => c.Restored.Settle()),
		new(c => MisnamedPairs.Run(c.Run), When: WithFingerprint),
		new(c => TextureBlocks.Run(c.Run)),
		new(c => FlatMaps.Run(c.Run)),
		new(c => SetTexturesRuns.Drop(c.Run, c.Components)),
		new(c => LateRegisters.Run(c.Run), When: WithFingerprint),
		new(c => TextureChecks.Run(c.Run, c.Matched, c.Components), When: WithFingerprint),
		new(c => FaceBlend.Run(c.Run, c.Components), When: WithFingerprint),
		new(c => PackedBlocks.Run(c.Run, c.Components), When: c => c.Run.Options.Pack),
	];

	private static bool WithFingerprint(SlotPassContext c) => c.Fingerprint is not null;

	private static bool WithoutFingerprint(SlotPassContext c) => c.Fingerprint is null;

	private static bool RabbitFxOn(SlotPassContext c) => c.Run.Options.RabbitFx;
}
