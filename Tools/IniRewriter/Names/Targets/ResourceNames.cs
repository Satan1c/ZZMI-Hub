using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Names.Style;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class ResourceNames
{
	public static Dictionary<IniSection, NameWords> Of(ModContext mod, ModFingerprint? fingerprint)
	{
		var named = new Dictionary<IniSection, NameWords>();
		var owners = fingerprint is null ? [] : ResourceOwners.Of(mod, fingerprint);

		foreach (var match in fingerprint?.Overrides ?? [])
		{
			foreach (var binding in match.Override.Bindings.Where(b => b.Resource is not null))
			{
				var owner = OwnerFor(owners, match, binding);
				if (Role(owner, binding) is { } role)
					named.TryAdd(binding.Resource!.Section, OverrideNames.Named(owner.Component, role.Part, role.Words));
			}
		}

		foreach (var resource in mod.Analysis.Resources.Values.Where(r => !named.ContainsKey(r.Section)))
		{
			if (FromFile(resource) is { } words)
				named[resource.Section] = NameWords.Same(words);
		}

		if (fingerprint is not null)
		{
			foreach (var (section, words) in DumpTextureNames.Of(mod, fingerprint, named))
				named[section] = words;
		}

		return named;
	}

	private static OverrideMatch OwnerFor(Dictionary<IniSection, OverrideMatch> owners, OverrideMatch match, ResourceBinding binding) =>
		BindingRoles.Buffer(binding.Slot) is not null && owners.TryGetValue(binding.Resource!.Section, out var owner) ? owner : match;

	private static (string? Part, string[] Words)? Role(OverrideMatch match, ResourceBinding binding)
	{
		if (BindingRoles.Buffer(binding.Slot) is { } buffer)
			return (buffer == NameWords.Ib ? OverrideNames.Part(match) : null, [buffer]);

		if (binding.IsSlot("this"))
			return match.Ref.Kind == HashKind.Texture ? (OverrideNames.Part(match), [match.Ref.Texture?.Slot ?? "Texture"]) : null;

		return BindingRoles.Texture(binding.Slot) is { } slot ? (OverrideNames.Part(match), [slot]) : null;
	}

	private static List<string>? FromFile(ResourceInfo resource)
	{
		if (resource.FileName is not { } file)
			return null;

		var stem = Path.GetFileNameWithoutExtension(file.Replace('\\', '/'));
		var words = NameBuilder.Words(stem).ToList();

		return words.Count > 0 && !MessyName.HasHash(stem) ? words : null;
	}
}
