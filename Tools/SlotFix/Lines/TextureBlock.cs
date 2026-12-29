using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Tools.SlotFix.Glow;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal sealed record BlockLine(string Slot, IniEntry Entry, string Resource);

internal sealed partial class TextureBlock(IniSection section, List<BlockLine> lines, bool conditional)
{
	public IniSection Section { get; } = section;

	public IReadOnlyList<BlockLine> Lines { get; } = lines;

	public bool Conditional { get; } = conditional;

	[GeneratedRegex(@"^Resource\\ZZMI\\(?<name>[^\\]+)$", RegexOptions.IgnoreCase)]
	private static partial Regex KeyRegex();

	public static IReadOnlyList<IniSection> Sections(IniDocument ini) =>
		[.. ini.Sections.Where(s => s.Kind is not (IniSectionKind.Resource or IniSectionKind.Include) && Of(s) is not null)];

	public static TextureBlock? Of(IniSection section)
	{
		var lines = section.Body.OfType<IniEntry>().Select(Line).OfType<BlockLine>().ToList();
		var nested = section.Walk().Count(e => e.Container != section.Body && Slot(e.Entry) is not null);

		return lines.Count + nested == 0 ? null : new TextureBlock(section, lines, nested > 0);
	}

	public IEnumerable<BlockLine> Main => Lines.Where(l => ZzmiSlots.Main.Contains(l.Slot));

	public BlockLine? At(string slot) => Lines.FirstOrDefault(l => l.Slot == slot);

	private static BlockLine? Line(IniEntry entry) =>
		Slot(entry) is { } slot && !string.IsNullOrWhiteSpace(entry.Value) ? new BlockLine(slot, entry, ModAnalysis.ResourceName(entry.ValueCode)) : null;

	private static string? Slot(IniEntry entry) =>
		KeyRegex().Match(entry.Key) is { Success: true } match ? ZzmiSlots.Named(match.Groups["name"].Value) : null;
}
