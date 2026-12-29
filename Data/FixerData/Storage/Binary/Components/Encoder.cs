using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Components;

internal sealed class Encoder(FixerTables tables, WriteStreams streams)
{
	public void Write(ComponentSnapshot component, ComponentSnapshot? reference, Kind kind)
	{
		streams[FixerStream.ComponentName].Number(tables.ComponentNames.Index(component.Name));

		if (reference is null)
			WriteFresh(component);
		else
			WriteAgainst(component, reference, kind);
	}

	private void WriteFresh(ComponentSnapshot component)
	{
		var optional = HashField.All.Skip(1).ToList();
		var mask = optional.Select((field, bit) => field.Get(component) is null ? 0 : 1 << bit).Sum();

		streams[FixerStream.ComponentMask].Byte((byte)mask);
		WriteHashes(component, HashField.All.Where(field => field.Stream == FixerStream.Ib || field.Get(component) is not null));
		WriteParts(component.Parts);
		WriteTextures(component.Parts);
		WriteLayouts(component.Layouts);
	}

	private void WriteAgainst(ComponentSnapshot component, ComponentSnapshot reference, Kind kind)
	{
		var same = HashField.All.Select(field => field.Get(component) == field.Get(reference)).ToList();
		var partsSame = SameParts(component.Parts, reference.Parts);
		var texturesSame = SameLists(component.Parts, reference.Parts, SameTextures);
		var layoutsSame = SameLayouts(component.Layouts, reference.Layouts);

		streams[kind.Flags].Byte(FlagsFor(same, partsSame, texturesSame, layoutsSame));

		foreach (var (field, isSame) in HashField.All.Zip(same))
			if (!isSame)
				WriteChanged(component, field, kind);

		if (!partsSame)
			WriteParts(component.Parts);

		if (!texturesSame)
			WriteTextures(component.Parts);

		if (!layoutsSame)
			WriteLayouts(component.Layouts);
	}

	private static byte FlagsFor(List<bool> sameHashes, bool partsSame, bool texturesSame, bool layoutsSame) =>
		(byte)(sameHashes.Select((isSame, bit) => isSame ? 1 << bit : 0).Sum()
			| (partsSame ? Flags.PartsSame : 0)
			| (texturesSame ? Flags.TexturesSame : 0)
			| (layoutsSame ? Flags.LayoutsSame : 0));

	private void WriteChanged(ComponentSnapshot component, HashField field, Kind kind)
	{
		var value = field.Get(component);

		if (field.Stream != FixerStream.Ib)
			streams[kind.Presence].Byte(value is null ? (byte)0 : (byte)1);

		if (value is not null || field.Stream == FixerStream.Ib)
			streams[field.Stream].Hash(value);
	}

	private void WriteHashes(ComponentSnapshot component, IEnumerable<HashField> fields)
	{
		foreach (var field in fields)
			streams[field.Stream].Hash(field.Get(component));
	}

	private void WriteParts(List<PartSnapshot> parts)
	{
		streams[FixerStream.PartCount].Number(parts.Count);

		long expectedFirst = 0;
		for (var i = 0; i < parts.Count; i++)
		{
			var part = parts[i];

			streams[FixerStream.ClassDelta].Signed((PartClasses.Offset(part.Class) - i) * 2 + (part.Classified ? 1 : 0));
			streams[FixerStream.FirstIndexDelta].Signed(part.FirstIndex - expectedFirst);
			streams[FixerStream.IndexCount].Number(part.IndexCount is { } count ? Triangles(count) + 1 : 0);

			expectedFirst = part.FirstIndex + (part.IndexCount ?? 0);
		}
	}

	private static int Triangles(int indexCount) =>
		indexCount >= 0 && indexCount % 3 == 0 ? indexCount / 3 : throw Unstorable.Because("index count", indexCount);

	private void WriteTextures(List<PartSnapshot> parts)
	{
		foreach (var part in parts)
		{
			streams[FixerStream.SlotSet].Number(tables.SlotSetOf(part.Textures));

			foreach (var texture in part.Textures)
				streams[FixerStream.TextureHash].Hash(texture.Hash);
		}
	}

	private void WriteLayouts(LayoutSet? layouts) =>
		streams[FixerStream.Layout].Number(layouts is null ? 0 : tables.LayoutSetOf(layouts) + 1);

	private static bool SameParts(List<PartSnapshot> a, List<PartSnapshot> b) =>
		SameLists(a, b, (x, y) => x.Class == y.Class && x.Classified == y.Classified && x.FirstIndex == y.FirstIndex && x.IndexCount == y.IndexCount);

	private static bool SameTextures(PartSnapshot a, PartSnapshot b) =>
		SameLists(a.Textures, b.Textures, (x, y) => x.Slot == y.Slot && x.Extension == y.Extension && x.Hash == y.Hash);

	private static bool SameLayouts(LayoutSet? a, LayoutSet? b) =>
		a is null || b is null
			? a is null && b is null
			: a.Position.SequenceEqual(b.Position) && a.Blend.SequenceEqual(b.Blend) && a.Texcoord.SequenceEqual(b.Texcoord);

	private static bool SameLists<T>(List<T> a, List<T> b, Func<T, T, bool> same) =>
		a.Count == b.Count && a.Zip(b).All(pair => same(pair.First, pair.Second));
}
