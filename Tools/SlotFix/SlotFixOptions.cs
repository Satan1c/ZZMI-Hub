using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Tools.SlotFix;

public sealed record SlotFixOptions
{
	public bool Fix { get; init; } = true;

	public bool Force { get; init; }

	public bool Pack { get; init; }

	public bool RabbitFx { get; init; }

	public bool Prune { get; init; } = true;

	public FixerIndex? Index { get; init; }

	public Func<LoaderInstall?, IGlowLayoutSource>? Glow { get; init; }
}
