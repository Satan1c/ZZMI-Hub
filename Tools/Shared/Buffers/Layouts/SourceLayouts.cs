using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public static class SourceLayouts
{
	public static VertexLayout? For(ComponentMatch match, BufferRole role, ResourceInfo resource, IReadOnlyList<LayoutDeclaration> declared)
	{
		if (declared.Count > 0)
			return Declared(match.Source?.Layouts?.Get(role), resource, declared);

		var identified = match.Source?.Layouts?.Get(role);
		if (identified is not null && (resource.Stride is null || resource.Stride == identified.Stride))
			return identified;

		return match.Character.Versions
			.AsEnumerable()
			.Reverse()
			.Select(v => v.Components.FirstOrDefault(c => c.Name.Equals(match.Component, StringComparison.OrdinalIgnoreCase))?.Layouts)
			.OfType<LayoutSet>()
			.Select(layouts => layouts.Get(role))
			.FirstOrDefault(layout => layout.Stride == resource.Stride);
	}

	private static VertexLayout? Declared(VertexLayout? game, ResourceInfo resource, IReadOnlyList<LayoutDeclaration> declared)
	{
		var layout = game?.Override(declared.Select(d => d.Change).ToList(), resource.Stride ?? game.Stride);
		return layout is { Fits: true } ? layout : null;
	}
}
