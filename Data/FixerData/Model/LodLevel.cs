namespace ZZMI_Hub.Data.FixerData.Model;

public sealed class LodLevel
{
	public int Level { get; set; }

	public List<ComponentSnapshot> Components { get; set; } = [];
}
