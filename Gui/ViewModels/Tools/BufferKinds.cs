using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public static class BufferKinds
{
	internal static IEnumerable<ResourceChoice> Buffers(ApiIniAnalysis mod, string root)
	{
		var slots = mod.Overrides.SelectMany(o => o.Bindings).ToLookup(b => b.Resource, b => b.Slot, StringComparer.OrdinalIgnoreCase);
		var name = Paths.Relative(root, mod.Path);

		return mod.Resources
			.Where(r => r.Stride is not null)
			.DistinctBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
			.Select(r => new ResourceChoice(r.Name, r.Stride, name, Of(r.Name, slots[r.Name]), mod.Path));
	}

	public static BufferKind Of(string name, IEnumerable<string> slots)
	{
		foreach (var slot in slots)
		{
			switch (slot.ToLowerInvariant())
			{
				case "vb0": return BufferKind.Position;
				case "vb1": return BufferKind.Texcoord;
				case "vb2": return BufferKind.Blend;
			}
		}

		return name switch
		{
			_ when name.Contains("Position", StringComparison.OrdinalIgnoreCase) => BufferKind.Position,
			_ when name.Contains("Texcoord", StringComparison.OrdinalIgnoreCase) => BufferKind.Texcoord,
			_ when name.Contains("Blend", StringComparison.OrdinalIgnoreCase) => BufferKind.Blend,
			_ => BufferKind.Any,
		};
	}
}
