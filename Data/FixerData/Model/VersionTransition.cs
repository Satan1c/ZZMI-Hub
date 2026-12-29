using System.Text.Json.Serialization;

namespace ZZMI_Hub.Data.FixerData.Model;

public sealed class VersionTransition
{
	public int From { get; set; }

	public int To { get; set; }

	public List<ComponentTransition> Components { get; set; } = [];
}

public sealed class ComponentTransition
{
	public string From { get; set; } = "";

	public List<ComponentTarget> Targets { get; set; } = [];

	[JsonIgnore]
	public bool IsSplit => Targets.Count > 1;
}

public sealed class ComponentTarget
{
	public string Component { get; set; } = "";

	public Dictionary<int, BoneLink> Bones { get; set; } = [];

	public List<PartFlow> Parts { get; set; } = [];
}

public sealed class BoneLink
{
	public int To { get; set; }

	public double Share { get; set; }
}

public sealed class PartFlow
{
	public string From { get; set; } = "";

	public string To { get; set; } = "";

	public int Vertices { get; set; }
}
