using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public sealed record LayoutSuggestion(VertexLayout From, VertexLayout To, Message Reason);

public static class LayoutSuggestions
{
	public static LayoutSuggestion? For(ModContext mod, FixerIndex index, string resource, BufferRole role) =>
		Identified(mod, index, resource, role) ?? ByStride(mod, index, resource, role);

	private static LayoutSuggestion? Identified(ModContext mod, FixerIndex index, string resource, BufferRole role)
	{
		foreach (var (plan, resources) in mod.Plan(index).Components)
		{
			var buffer = resources.Of(role).FirstOrDefault(r => r.Name.Equals(resource, StringComparison.OrdinalIgnoreCase));
			if (buffer is null || SourceLayouts.For(plan.Match, role, buffer, resources.DeclaredFor(role)) is not { } source)
				continue;

			var target = plan.Targets.Select(t => t.Latest?.Layouts).OfType<LayoutSet>().FirstOrDefault()?.Get(role);
			var to = target is { Elements.Count: > 0 } ? target : source;
			return new LayoutSuggestion(source, to, Message.Of(MessageCode.LayoutsFromFixerData, plan.Match.Owner));
		}

		return null;
	}

	private static LayoutSuggestion? ByStride(ModContext mod, FixerIndex index, string resource, BufferRole role)
	{
		var stride = mod.NamespaceAnalysis.ResourceNamed(resource)?.Stride;
		var common = index.Database.Characters
			.SelectMany(c => c.Versions)
			.SelectMany(v => v.Components)
			.Select(c => c.Layouts?.Get(role))
			.OfType<VertexLayout>()
			.Where(l => l.Elements.Count > 0 && l.Stride == stride)
			.GroupBy(LayoutSpec.Describe)
			.MaxBy(g => g.Count())
			?.First();

		return common is null ? null : new LayoutSuggestion(common, common, Message.Of(MessageCode.LayoutsByStride, stride));
	}
}
