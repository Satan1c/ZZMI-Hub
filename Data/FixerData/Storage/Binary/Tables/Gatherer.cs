using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

internal static class Gatherer
{
	public static FixerTables Gather(FixerDatabase database)
	{
		var components = database.Characters.SelectMany(AllComponents).ToList();

		var characterNames = StringTable.Sorted(database.Characters.Select(c => c.Name));
		var componentNames = StringTable.Sorted(components.Select(c => c.Name).Concat(TransitionNames(database)).Concat(database.Characters.SelectMany(c => c.Textures.Keys)));
		var slotKeys = StringTable.Sorted(components.SelectMany(c => c.Parts).SelectMany(p => p.Textures).Select(FixerTables.SlotKey));
		var layoutStrings = StringTable.Sorted(components.Where(c => c.Layouts is not null).SelectMany(c => FixerTables.LayoutLists(c.Layouts!)).SelectMany(list => list));

		var slotSets = MostUsedFirst(
			components.SelectMany(c => c.Parts).Select(p => p.Textures.Select(t => slotKeys.Index(FixerTables.SlotKey(t))).ToArray()),
			FixerTables.SetKey);
		var layoutSets = MostUsedFirst(
			components.Where(c => c.Layouts is not null)
				.Select(c => FixerTables.LayoutLists(c.Layouts!).Select(list => list.Select(layoutStrings.Index).ToArray()).ToArray()),
			FixerTables.LayoutSetKey);

		return new FixerTables(database.Source, characterNames, componentNames, slotKeys, slotSets, layoutStrings, layoutSets);
	}

	public static IEnumerable<ComponentSnapshot> AllComponents(CharacterHistory character) =>
		character.Versions.SelectMany(v => v.Components).Concat(character.Lods.SelectMany(l => l.Components));

	private static IEnumerable<string> TransitionNames(FixerDatabase database) =>
		database.Characters.SelectMany(c => c.Transitions).SelectMany(t => t.Components)
			.SelectMany(step => step.Targets.Select(target => target.Component).Prepend(step.From));

	private static List<T> MostUsedFirst<T>(IEnumerable<T> sets, Func<T, string> key) =>
		[.. sets.GroupBy(key).OrderByDescending(group => group.Count())
			.ThenBy(group => group.Key, StringComparer.Ordinal)
			.Select(group => group.First())];
}
