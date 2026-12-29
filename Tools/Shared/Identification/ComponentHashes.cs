using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Identification;

public static class ComponentHashes
{
	public static string? Of(ComponentSnapshot component, HashRef reference) => reference.Kind switch
	{
		HashKind.Ib => component.Ib,
		HashKind.Position => component.Position,
		HashKind.Blend => component.Blend,
		HashKind.Texcoord => component.Texcoord,
		HashKind.Draw => component.Draw,
		_ => Part(component, reference.Part!.Class)?.Textures
			.FirstOrDefault(t => t.Slot.Equals(reference.Texture!.Slot, StringComparison.OrdinalIgnoreCase))?.Hash,
	};

	public static PartSnapshot? Part(ComponentSnapshot component, string partClass) =>
		component.Parts.FirstOrDefault(p => p.Class.Equals(partClass, StringComparison.OrdinalIgnoreCase));
}
