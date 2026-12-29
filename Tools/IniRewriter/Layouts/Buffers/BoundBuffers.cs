using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Buffers;

internal sealed record BoundBuffers(
	ComponentSections Component, string Position, string? Texcoord, string Blend, string Draw, bool Converted)
{
	public static BoundBuffers Of(
		ComponentSections component, string position, string? texcoord, string blend, string draw, bool converted) =>
		new(
			component, Resource(position), texcoord is null ? null : Resource(texcoord), Resource(blend), Squeezed(draw),
			converted);

	public bool Matches(string position, string? texcoord, string blend, string draw) =>
		Same(Position, Resource(position)) && Same(Blend, Resource(blend)) && Same(Draw, Squeezed(draw))
		&& (texcoord is null || Texcoord is not null && Same(Texcoord, Resource(texcoord)));

	private static string Resource(string value) => ModAnalysis.ResourceName(value);

	private static string Squeezed(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));

	private static bool Same(string left, string right) => left.Equals(right, StringComparison.OrdinalIgnoreCase);
}
