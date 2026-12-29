using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal sealed class Decoder(FixerTables tables, ReadStreams streams)
{
	private readonly DecodeBudget _budget = new();

	public DecodeBudget Budget => _budget;

	public long Spent => _budget.Spent;

	public ComponentSnapshot Read(Func<string, ComponentSnapshot?> referenceOf, Kind kind)
	{
		var name = tables.ComponentNames[streams[FixerStream.ComponentName].Count()];
		var component = new ComponentSnapshot { Name = name };

		if (referenceOf(name) is { } reference)
			ReadAgainst(component, reference, kind);
		else
			ReadFresh(component);

		return component;
	}

	private void ReadFresh(ComponentSnapshot component)
	{
		var mask = streams[FixerStream.ComponentMask].Byte();

		HashField.All[0].Set(component, streams[FixerStream.Ib].Hash());
		foreach (var (bit, field) in HashField.All.Skip(1).Index())
			if ((mask >> bit & 1) != 0)
				field.Set(component, streams[field.Stream].Hash());

		component.Parts = ReadParts();
		ReadTextures(component.Parts);
		component.Layouts = ReadLayouts();
	}

	private void ReadAgainst(ComponentSnapshot component, ComponentSnapshot reference, Kind kind)
	{
		var flags = streams[kind.Flags].Byte();

		foreach (var (bit, field) in HashField.All.Index())
			field.Set(component, (flags >> bit & 1) != 0 ? field.Get(reference) : ReadChanged(field, kind));

		component.Parts = (flags & Flags.PartsSame) != 0 ? CopyStructure(reference.Parts) : ReadParts();

		if ((flags & Flags.TexturesSame) != 0)
			CopyTextures(reference.Parts, component.Parts);
		else
			ReadTextures(component.Parts);

		component.Layouts = (flags & Flags.LayoutsSame) != 0 ? CopyLayouts(reference.Layouts) : ReadLayouts();
	}

	private string? ReadChanged(HashField field, Kind kind) =>
		field.Stream != FixerStream.Ib && streams[kind.Presence].Byte() == 0 ? null : streams[field.Stream].Hash();

	private List<PartSnapshot> ReadParts()
	{
		var parts = new List<PartSnapshot>();
		long expectedFirst = 0;

		for (var i = streams[FixerStream.PartCount].Count(); i > 0; i--)
		{
			_budget.Spend(1);
			var count = streams[FixerStream.IndexCount].Number();
			var classDelta = streams[FixerStream.ClassDelta].Signed();
			var part = new PartSnapshot
			{
				Class = PartClasses.FromOffset(parts.Count + (classDelta >> 1)),
				Classified = (classDelta & 1) != 0,
				FirstIndex = ByteCursor.Narrow(expectedFirst + streams[FixerStream.FirstIndexDelta].Signed()),
				IndexCount = count == 0 ? null : ByteCursor.Narrow((count - 1) * 3),
			};

			expectedFirst = part.FirstIndex + (part.IndexCount ?? 0);
			parts.Add(part);
		}

		return parts;
	}

	private void ReadTextures(List<PartSnapshot> parts)
	{
		foreach (var part in parts)
		{
			var set = tables.TexturesOf(streams[FixerStream.SlotSet].Count(), _budget);
			part.Textures = [.. set.Select(texture => new TextureSlot { Slot = texture.Slot, Extension = texture.Extension, Hash = streams[FixerStream.TextureHash].Hash() })];
		}
	}

	private LayoutSet? ReadLayouts() => streams[FixerStream.Layout].Count() is var index and > 0 ? tables.LayoutsOf(index - 1, _budget) : null;

	private List<PartSnapshot> CopyStructure(List<PartSnapshot> parts)
	{
		_budget.Spend(parts.Count);
		return [.. parts.Select(Clones.StructureOf)];
	}

	private void CopyTextures(List<PartSnapshot> from, List<PartSnapshot> to)
	{
		if (from.Count != to.Count)
			throw ByteCursor.Corrupt("A component reuses the textures of a reference with other parts.");

		_budget.Spend(from.Sum(part => part.Textures.Count));

		foreach (var (source, target) in from.Zip(to))
			target.Textures = [.. source.Textures.Select(Clones.Of)];
	}

	private LayoutSet? CopyLayouts(LayoutSet? layouts)
	{
		if (layouts is null)
			return null;

		_budget.Spend(ModelSize.LayoutWeight(layouts.Position.Count + layouts.Blend.Count + layouts.Texcoord.Count));
		return Clones.Of(layouts);
	}
}
