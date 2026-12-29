using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.DhashFilter.Draws;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal sealed record OverridesByHash(ILookup<string, CallNode> Nodes, IReadOnlyList<CallNode> Unhashed)
{
	public static OverridesByHash Of(NamespaceCache group)
	{
		var overrides = (
			from member in @group.Members
			from section in member.Ini.Sections
			where SharedDraws.ActsOnDraws(section)
			select (Hash: SharedDraws.HashOf(section), Node: new CallNode(member, section))).ToList();

		return new OverridesByHash(
			overrides.Where(o => o.Hash is not null).ToLookup(o => o.Hash!, o => o.Node, StringComparer.OrdinalIgnoreCase),
			[.. overrides.Where(o => o.Hash is null).Select(o => o.Node)]);
	}
}
