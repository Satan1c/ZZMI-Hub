using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.Generator;

internal sealed record BuiltHistory(string Category, CharacterHistory History, int? GeometryDumps)
{
	public List<ComponentSnapshot> Latest => History.Versions is [.., var latest] ? latest.Components : [];
}

internal static class DumpCoverage
{
	public static void Report(IReadOnlyList<BuiltHistory> built, IProgress<string>? progress)
	{
		foreach (var category in built.GroupBy(b => b.Category))
		{
			var (layouts, components) = Count(category);
			if (components > 0 && layouts == 0)
				progress?.Report($"warning: {category.Key}: {Plural.Count(components, "component", "components")} without a readable dump");
		}

		var total = Count(built);
		var geometry = built.Any(b => b.GeometryDumps is not null) ? $", geometry dumps: {built.Sum(b => b.GeometryDumps)}" : "";
		progress?.Report($"Layouts: {total.Layouts} of {Plural.Count(total.Components, "component", "components")}{geometry}");
	}

	private static (int Layouts, int Components) Count(IEnumerable<BuiltHistory> built)
	{
		var components = built.SelectMany(b => b.Latest).ToList();

		return (components.Count(c => c.Layouts is not null), components.Count);
	}
}
