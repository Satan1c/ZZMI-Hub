using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Identification;

public sealed class ComponentResources
{
	private static readonly Dictionary<string, BufferRole> Slots = new(StringComparer.OrdinalIgnoreCase)
	{
		["vb0"] = BufferRole.Position,
		["vb1"] = BufferRole.Texcoord,
		["vb2"] = BufferRole.Blend,
	};

	private ComponentResources(List<ResourceBinding> bindings, List<LayoutDeclaration> declarations)
	{
		Bindings = bindings;

		Buffers = bindings
			.Where(b => b.Resource is not null && Slots.ContainsKey(b.Slot))
			.GroupBy(b => Slots[b.Slot])
			.ToDictionary(g => g.Key, g => Distinct(g.Select(b => b.Resource!)));

		IndexBuffers = Distinct(bindings.Where(b => b.Resource is not null && b.IsSlot("ib")).Select(b => b.Resource!));

		Declarations = declarations
			.Where(d => Slots.ContainsKey(d.Slot))
			.GroupBy(d => Slots[d.Slot])
			.ToDictionary(g => g.Key, g => g.ToList());
	}

	public IReadOnlyList<ResourceBinding> Bindings { get; }

	public IReadOnlyDictionary<BufferRole, List<ResourceInfo>> Buffers { get; }

	public IReadOnlyList<ResourceInfo> IndexBuffers { get; }

	public IReadOnlyDictionary<BufferRole, List<LayoutDeclaration>> Declarations { get; }

	public IReadOnlyList<ResourceInfo> Of(BufferRole role) => Buffers.TryGetValue(role, out var list) ? list : [];

	public IReadOnlyList<LayoutDeclaration> DeclaredFor(BufferRole role) => Declarations.TryGetValue(role, out var list) ? list : [];

	public IReadOnlyList<ResourceBinding> BindingsOf(ResourceInfo resource) => Bindings.Where(b => b.Resource == resource).ToList();

	public static ComponentResources Find(ModFingerprint fingerprint, ComponentMatch component)
	{
		var overrides = fingerprint.For(component).Select(o => o.Override).ToList();
		return new ComponentResources(
			overrides.SelectMany(o => o.Bindings).DistinctBy(b => b.Entry.Entry).ToList(),
			overrides.SelectMany(o => o.Layouts).DistinctBy(d => d.Entry.Entry).ToList());
	}

	private static List<ResourceInfo> Distinct(IEnumerable<ResourceInfo> resources) =>
		resources.DistinctBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
}
