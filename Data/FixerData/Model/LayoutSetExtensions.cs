using ZZMI_Hub.Core.Buffers.Layouts;

namespace ZZMI_Hub.Data.FixerData.Model;

public static class LayoutSetExtensions
{
	public static VertexLayout Get(this LayoutSet layouts, BufferRole role) => LayoutSpec.Parse(role switch
	{
		BufferRole.Position => layouts.Position,
		BufferRole.Blend => layouts.Blend,
		_ => layouts.Texcoord,
	});

	public static LayoutSet ToLayoutSet(this IReadOnlyDictionary<BufferRole, VertexLayout> layouts) => new()
	{
		Position = [.. LayoutSpec.Elements(layouts[BufferRole.Position])],
		Blend = [.. LayoutSpec.Elements(layouts[BufferRole.Blend])],
		Texcoord = [.. LayoutSpec.Elements(layouts[BufferRole.Texcoord])],
	};
}
