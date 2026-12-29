using System.Text;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tests.Game;

internal static class SampleInstall
{
	private const string MainIni = """
		[Include]
		include = ZZMI.ini
		include = SlotFix.ini
		include_recursive = Mods

		""";

	private const string ZzmiIni = """
		namespace = ZZMI

		[CommandListSetTextures]

		[ResourceFlatNormalMap]

		""";

	private const string SlotFixHeader = """
		namespace = SlotFix

		[CommandList.SlotFix.CharactersWeapons.Glow]

		""";

	private static IEnumerable<string> Slots => MainTextures.Slots.Values.Concat(SampleGame.Glow.Select(g => g.Slot)).Distinct();

	public static void Write(string folder)
	{
		File.WriteAllText(Path.Combine(folder, "d3dx.ini"), MainIni);
		File.WriteAllText(Path.Combine(folder, "ZZMI.ini"), ZzmiIni + string.Concat(Slots.Select(slot => $"[Resource{slot}]\n\n")));
		File.WriteAllText(Path.Combine(folder, "SlotFix.ini"), SlotFixHeader + string.Concat(SampleGame.Glow.GroupBy(g => g.Target).Select(Branch)));
		SampleGame.Database.Save(DataOf(folder, SampleData.Characters));
		new FixerDatabase().Save(DataOf(folder, SampleData.Empty));
	}

	public static string DataOf(string folder, SampleData data) => Path.Combine(folder, $"{data}.json");

	private static string Branch(IGrouping<string, GlowRegister> target)
	{
		var branch = new StringBuilder($"; {target.Key}\nif $part == 1\n");
		foreach (var glow in target)
			branch.Append($"\tps-t{glow.Register} = ref Resource\\ZZMI\\{glow.Slot} unless_null\n");

		return branch.Append("endif\n").ToString();
	}
}
