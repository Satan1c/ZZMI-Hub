using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Geometry;

namespace ZZMI_Hub.Data.Generator.Lods;

internal sealed class Lod0Geometry(GeometryLoader? assets, CharacterVersion latest, GeometryLoader? lods, CharacterVersion lodsVersion, IReadOnlySet<ComponentSnapshot> fromAssets)
{
	public ComponentGeometry? Load(ComponentSnapshot component) =>
		fromAssets.Contains(component) ? assets?.Load(latest, component) : lods?.Load(lodsVersion, component);
}
