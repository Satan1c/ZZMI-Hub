using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.ComponentSplitter;

internal sealed record ModSkins(ResourceInfo Resource, VertexLayout Layout, byte[] Data, IReadOnlyList<IReadOnlySet<string>> Cases)
{
	public static List<ModSkins> ReadAll(ModContext mod, ComponentMatch match, ComponentResources resources) =>
		resources.Of(BufferRole.Blend).Select(r => Read(mod, match, resources, r)).OfType<ModSkins>().ToList();

	private static ModSkins? Read(ModContext mod, ComponentMatch match, ComponentResources resources, ResourceInfo resource)
	{
		if (resource.FullPath is not { } path || !mod.Files.Exists(path))
			return null;

		var layout = SourceLayouts.For(match, BufferRole.Blend, resource, resources.DeclaredFor(BufferRole.Blend));
		var data = mod.Files.ReadBeforeStep(path);
		if (layout is null || layout.Stride == 0 || data.Length % layout.Stride != 0)
			return null;

		var cases = resources.BindingsOf(resource).Select(b => BranchKeys.Of(b.Entry.Scope)).ToList();
		return new ModSkins(resource, layout, data, cases);
	}
}
