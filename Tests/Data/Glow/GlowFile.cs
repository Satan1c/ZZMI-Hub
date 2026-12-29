using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Glow;
using ZZMI_Hub.Data.Glow.Layouts;

namespace ZZMI_Hub.Tests.Data.Glow;

internal static class GlowFile
{
	public const string Header = "namespace = SlotFix\n\n[CommandList.SlotFix.CharactersWeapons.Glow]\n";

	public static readonly AssetComponents Assets = AssetComponents.From(new FixerDatabase
	{
		Characters =
		[
			Character("Nan", [Component("Cape", "A")], [Component("Body", "A", "B"), Component("Head", "A")]),
			Character("Wen", [Component("Body", "A")]),
			Character("Odd", [Component("Body", "A"), Component("BodyA", "A")]),
			Character("Kit", [new ComponentSnapshot { Name = "Body", Parts = [new PartSnapshot { Class = "A" }] }]),
		],
	});

	public static GlowLayouts Read(string section) => Parser.Parse(IniDocument.Parse(Header + section), Assets);

	public static string Branch(string name, string slot) => $"; {name}\nif $part == 1\n\tps-t8 = ref Resource\\ZZMI\\{slot}\nendif\n";

	public static string Slots(this IGlowLayoutSource source, string character, string component, string part) =>
		source.Find(character, component, part) is { } layout ? string.Join(' ', layout.Slots.OrderBy(slot => slot.Key).Select(slot => $"{slot.Key}:{slot.Value}")) : "";

	private static CharacterHistory Character(string name, params List<ComponentSnapshot>[] versions) => new()
	{
		Name = name,
		Versions = [.. versions.Select((components, index) => new CharacterVersion { Index = index, Date = new DateOnly(2025, 1 + index, 1), Components = components })],
	};

	private static ComponentSnapshot Component(string name, params string[] letters) =>
		new() { Name = name, Parts = [.. letters.Select(letter => new PartSnapshot { Class = letter, Classified = true })] };
}
