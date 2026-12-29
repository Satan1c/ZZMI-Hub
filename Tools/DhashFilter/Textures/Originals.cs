using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.DhashFilter.Draws;
using ZZMI_Hub.Tools.DhashFilter.Filters;

namespace ZZMI_Hub.Tools.DhashFilter.Textures;

internal sealed record Original(ulong Dhash, string? Format);

internal sealed class Originals(FixerIndex index)
{
	public Answer<Original> Of(DrawnPart drawn, string role)
	{
		var texture = TextureOf(drawn, role);
		if (texture is null || Traits(drawn, texture) is not { Dhash: { } dhash } traits)
			return Answer<Original>.Skip(MessageCode.FilterDhashUnknown);

		if (index.IsSharedTextureHash(texture.Hash) && UsersOf(texture, drawn.Component) > 1)
			return Answer<Original>.Skip(MessageCode.FilterHashShared);

		if (FlatDhash.Is(dhash))
			return Answer<Original>.Skip(MessageCode.FilterOriginalFlat);

		var original = new Original(dhash, traits.Format);

		return drawn.Part.Textures.Any(other => !SameHash(other, texture) && Takes(original, Traits(drawn, other)))
			? Answer<Original>.Skip(MessageCode.FilterAmbiguous)
			: Answer<Original>.Of(original);
	}

	public static bool MayBeSame(FilterTarget target, DrawnPart? drawn, string role)
	{
		if (drawn is null || TextureOf(drawn, role) is not { } texture)
			return role.Equals(target.Role, StringComparison.OrdinalIgnoreCase);

		return Traits(drawn, texture) is { Dhash: not null } traits
			? Takes(target.Original, traits)
			: SameHash(TextureOf(target.Drawn, target.Role)!, texture);
	}

	private static TextureSlot? TextureOf(DrawnPart drawn, string role) =>
		drawn.Part.Textures.FirstOrDefault(texture => texture.Slot.Equals(role, StringComparison.OrdinalIgnoreCase));

	private static TextureTraits? Traits(DrawnPart drawn, TextureSlot texture) =>
		FixerIndex.Texture(drawn.Match.Character, drawn.Component, texture.Hash);

	private static int UsersOf(TextureSlot texture, ComponentSnapshot component) =>
		component.Parts.Select(part => part.Textures).Distinct().Count(textures => textures.Any(t => SameHash(t, texture)));

	private static bool SameHash(TextureSlot first, TextureSlot second) => first.Hash.Equals(second.Hash, StringComparison.OrdinalIgnoreCase);

	private static bool Takes(Original original, TextureTraits? other) =>
		other?.Dhash is { } dhash && Matching.Matches(original.Dhash, dhash) && MayShareFormat(original.Format, other.Format);

	private static bool MayShareFormat(string? first, string? second) =>
		first is null || second is null || first.Equals(second, StringComparison.OrdinalIgnoreCase);
}
