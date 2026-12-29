using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.Glow;
using ZZMI_Hub.Data.Glow.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.SlotFix;

public sealed class SlotFixTool : ITool
{
	public static readonly ToolOption Force = new(
		"force", "Also read texture files of mods already set up, and of textures whose slot is already known, and set black glow textures to EmptyGlowMap");

	public static readonly ToolOption Pack = new(
		"pack", "Share one command list between sections that set identical textures");

	public static readonly ToolOption RabbitFx = new(
		"rabbitfx", "Set the textures that a section only gets from RabbitFX through ZZMI's SetTextures instead");

	public static readonly ToolOption Prune = ToolOption.Choice(
		"prune", "Remove the sections and resources that SlotFix left without effect", "on", "on", "off");

	public string Id => ToolIds.SlotFix;

	public string Summary => "Write the Resource\\ZZMI texture lines that ZZMI's SlotFix reads, and tidy the ones a mod has";

	public IReadOnlyList<ToolOption> Options => [Force, Pack, RabbitFx, Prune];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings)
	{
		var index = OptionalFixerData.Of(services);

		return new SlotFixStep(new SlotFixOptions
		{
			Force = settings.Flag(Force.Name),
			Pack = settings.Flag(Pack.Name),
			RabbitFx = settings.Flag(RabbitFx.Name),
			Prune = settings.Choice(Prune).Equals("on", StringComparison.OrdinalIgnoreCase),
			Index = index,
			Glow = GlowSource(services, index),
		});
	}

	public static IModStep CreateCheck(ToolServices services)
	{
		var index = OptionalFixerData.Of(services);

		return new SlotFixStep(new SlotFixOptions { Fix = false, Index = index, Glow = GlowSource(services, index) });
	}

	private static Func<LoaderInstall?, IGlowLayoutSource>? GlowSource(ToolServices services, FixerIndex? index)
	{
		if (services.Find<IGlowLayoutSource>() is { } given)
			return _ => given;

		// Waiting in a caller with a synchronization context could deadlock, so this runs on the thread pool.
		return index is null ? null : install =>
			Task.Run(() => GlowLayoutFiles.Open(install, AssetComponents.From(index.Database))).GetAwaiter().GetResult();
	}
}
