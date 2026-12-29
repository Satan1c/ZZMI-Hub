using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.DhashFilter.Draws;

namespace ZZMI_Hub.Tools.DhashFilter.Textures;

internal sealed class UnrestoredTextures(IReadOnlyList<ModContext> group, Mates mates, FixerIndex index)
{
	private readonly Lazy<List<BoundTexture>> _bound = new(() => Find(group, mates, index));

	private readonly record struct BoundTexture(Flow Flow, bool IsOutside, string Role, DrawnPart? Drawn);

	public bool Hide(FilterTarget target, Func<Flow, bool> leavesBound) => _bound.Value.Any(texture =>
		Originals.MayBeSame(target, texture.Drawn, texture.Role) && (texture.IsOutside || leavesBound(texture.Flow)));

	private static List<BoundTexture> Find(IReadOnlyList<ModContext> group, Mates mates, FixerIndex index)
	{
		var draws = mates.OfMod.Where(flow => !IsOfTexture(flow.Root, index)).ToList();
		var parts = DrawnParts.Of(draws.Select(flow => flow.Holder).Distinct(), index);

		return [.. draws.SelectMany(flow => Of(flow, !group.Contains(flow.Holder), parts)).Distinct()];
	}

	private static bool IsOfTexture(IniSection root, FixerIndex index) =>
		SharedDraws.HashOf(root) is { } hash && index.Find(hash) is { Count: > 0 } refs && refs.All(r => r.Kind == HashKind.Texture);

	private static IEnumerable<BoundTexture> Of(Flow flow, bool isOutside, DrawnParts parts) =>
		from line in LinesOf(flow)
		where TextureKeys.IsFixedSlotLine(line.Entry) || TextureKeys.IsPostSlotLine(line.Entry) || (isOutside && TextureKeys.IsSlotFixLine(line.Entry))
		let role = TextureRoles.Of(flow.Holder, line.Entry)
		where role is not null
		from drawn in PartsOf(flow, line, parts)
		select new BoundTexture(flow, isOutside, role, drawn);

	private static IEnumerable<ScopedEntry> LinesOf(Flow flow) => flow.Steps.SelectMany(step => step.Behind is { } behind
		? behind.Lines.Select(line => line with { Scope = [.. step.Line.Scope, .. line.Scope] })
		: [step.Line]);

	private static IEnumerable<DrawnPart?> PartsOf(Flow flow, ScopedEntry line, DrawnParts parts) =>
		parts.Find(flow.Root, line.Scope).Value is { } drawn
			? parts.OfTiedOwners(drawn, flow.Root, line.Scope).Select(tied => tied.Value).Prepend(drawn)
			: [null];
}
