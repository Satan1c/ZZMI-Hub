using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

internal static class FixerTableStorage
{
	public static void Write(FixerTables tables, ByteSink sink)
	{
		sink.Text(tables.Source);
		tables.CharacterNames.Write(sink);
		tables.ComponentNames.Write(sink);
		tables.SlotKeys.Write(sink);

		sink.Number(tables.SlotSets.Count);
		foreach (var set in tables.SlotSets)
			WriteIndices(sink, set);

		tables.LayoutStrings.Write(sink);

		sink.Number(tables.LayoutSets.Count);
		foreach (var set in tables.LayoutSets)
			foreach (var list in set)
				WriteIndices(sink, list);
	}

	public static FixerTables Read(ByteCursor cursor)
	{
		var source = cursor.Text();
		var characterNames = StringTable.Read(cursor);
		var componentNames = StringTable.Read(cursor);
		var slotKeys = StringTable.Read(cursor);
		var slotSets = ReadSets(cursor, () => ReadIndices(cursor));
		var layoutStrings = StringTable.Read(cursor);
		var layoutSets = ReadSets(cursor, () => new[] { ReadIndices(cursor), ReadIndices(cursor), ReadIndices(cursor) });

		return new FixerTables(source, characterNames, componentNames, slotKeys, slotSets, layoutStrings, layoutSets);
	}

	private static void WriteIndices(ByteSink sink, int[] indices)
	{
		sink.Number(indices.Length);
		foreach (var index in indices)
			sink.Number(index);
	}

	private static int[] ReadIndices(ByteCursor cursor)
	{
		var indices = new List<int>();
		for (var remaining = cursor.Count(); remaining > 0; remaining--)
			indices.Add(cursor.Count());

		return [.. indices];
	}

	private static List<T> ReadSets<T>(ByteCursor cursor, Func<T> read)
	{
		var sets = new List<T>();
		for (var remaining = cursor.Count(); remaining > 0; remaining--)
			sets.Add(read());

		return sets;
	}
}
