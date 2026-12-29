using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.SlotFix.Overrides;

namespace ZZMI_Hub.Tools.SlotFix;

internal sealed class SlotPassContext(
	SlotRun run,
	ModFingerprint? fingerprint,
	RestoredOverrides restored,
	Action<SlotRun, List<ComponentSections>> placeGlow)
{
	public SlotRun Run { get; } = run;

	public ModFingerprint? Fingerprint { get; } = fingerprint;

	public RestoredOverrides Restored { get; } = restored;

	public Action<SlotRun, List<ComponentSections>> PlaceGlow { get; } = placeGlow;

	public ModFingerprint Matched => Fingerprint!;

	public List<ComponentSections> Components { get; private set; } = [];

	public void ReadComponents() => Components = TextureConversion.Components(Run, Matched);
}
