using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.LodOverrides;

public sealed class LodOverridesTool : ITool
{
	public static readonly ToolOption Dumps = new(
		"dumps", "A folder of your own LoD dumps (<Name>LoD0, <Name>LoD1, ... with hash.json) for what fixer data does not cover", ToolOptionKind.Text);

	public static readonly ToolOption SeparateInis = new(
		"separate-inis", "Write each level's overrides in an .ini of its own (<name> LoD1.ini), so a level can be turned off by disabling one file");

	public string Id => ToolIds.Lod;

	public string Summary => "Add overrides for LoD1 and LoD2, so mods keep showing at a distance";

	public IReadOnlyList<ToolOption> Options => [Dumps, SeparateInis];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) =>
		new LodStep(
			settings.Value(Dumps) is { Length: > 0 } folder ? new FixerIndex(LodDumps.Load(folder)) : services.Require<FixerIndex>(),
			settings.Flag(SeparateInis.Name));
}
