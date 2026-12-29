using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public sealed record BufferUser(string Name, IReadOnlyList<ResourceBinding> Bindings, IReadOnlyList<IniSection> Overrides)
{
	public static BufferUser Of(ModFingerprint fingerprint, ComponentMatch match, ComponentResources resources) =>
		new(match.Component, resources.Bindings, fingerprint.For(match).Select(o => o.Override.Section).ToList());

	public List<ResourceBinding> BindingsOf(IniSection resource) => Bindings.Where(b => b.Resource?.Section == resource).ToList();

	public List<ResourceBinding> OtherBindingsOf(ModContext mod, IniSection resource) =>
		mod.NamespaceGroup
			.SelectMany(member => member.NamespaceAnalysis.Overrides)
			.Where(o => !Overrides.Contains(o.Section))
			.SelectMany(o => o.Bindings)
			.Where(b => b.Resource?.Section == resource)
			.ToList();
}
