using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Tools.Ttl;

public sealed class TtlTool : ITool
{
	public string Id => ToolIds.Ttl;

	public string Summary => "Replace CustomShader transparency with the Texture Transparency Library (TTL)";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => true;

	public IModStep Create(ToolServices services, ToolSettings settings) => new TtlStep(fix: true);

	public static IModStep CreateCheck(ToolServices services) => new TtlStep(fix: false);
}
