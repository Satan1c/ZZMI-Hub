using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Components;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Lookup;

internal sealed class BorrowedTextures
{
	private const string LenderClass = "A";

	private readonly DecodeBudget _budget = new();

	public static FixerDatabase Fill(FixerDatabase database)
	{
		var textures = new BorrowedTextures();

		return new FixerDatabase
		{
			Schema = database.Schema,
			Generated = database.Generated,
			Source = database.Source,
			Characters = [.. database.Characters.Select(textures.Fill)],
			SharedHashes = database.SharedHashes,
		};
	}

	private CharacterHistory Fill(CharacterHistory character) => new()
	{
		Name = character.Name,
		Versions = [.. character.Versions.Select(v => new CharacterVersion { Index = v.Index, Date = v.Date, Components = Fill(v.Components) })],
		Transitions = character.Transitions,
		Lods = [.. character.Lods.Select(lod => new LodLevel { Level = lod.Level, Components = Fill(lod.Components) })],
		Textures = character.Textures,
	};

	private List<ComponentSnapshot> Fill(List<ComponentSnapshot> components) => [.. components.Select(Fill)];

	private ComponentSnapshot Fill(ComponentSnapshot component)
	{
		var lender = component.Parts.FirstOrDefault(p => p.Class.Equals(LenderClass, StringComparison.OrdinalIgnoreCase));
		if (lender is null || lender.Textures.Count == 0 || component.Parts.All(p => p.Textures.Count > 0))
			return component;

		return new ComponentSnapshot
		{
			Name = component.Name,
			Ib = component.Ib,
			Position = component.Position,
			Blend = component.Blend,
			Texcoord = component.Texcoord,
			Draw = component.Draw,
			Parts = [.. component.Parts.Select(p => p.Textures.Count > 0 ? p : Borrow(p, lender.Textures))],
			Layouts = component.Layouts,
			Rotation = component.Rotation,
			Offset = component.Offset,
			BoneRemap = component.BoneRemap,
		};
	}

	private PartSnapshot Borrow(PartSnapshot part, List<TextureSlot> lent)
	{
		_budget.Spend(lent.Count);

		var filled = Clones.StructureOf(part);
		filled.Textures = lent;

		return filled;
	}
}
