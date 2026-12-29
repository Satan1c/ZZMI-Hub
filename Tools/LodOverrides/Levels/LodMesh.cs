using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.LodOverrides.Levels;

internal static class LodMesh
{
	public static ComponentSnapshot? Of(ComponentMatch component, LodLevel level) =>
		level.Components.FirstOrDefault(c => c.Name.Equals(component.Component, StringComparison.OrdinalIgnoreCase));
}
