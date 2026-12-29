using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Textures.Slots;
using ZZMI_Hub.Data.Glow.Layouts;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.SlotFix.Branches;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix.Glow;

internal static class GlowPlacement
{
	public static void Run(SlotRun run, IGlowLayoutSource source, List<ComponentSections> components)
	{
		foreach (var component in components)
		{
			foreach (var part in component.Ib.Where(s => run.Ini.Sections.Contains(s)))
			{
				if (LayoutOf(source, component, part) is { } layout)
					Place(run, part, layout);
			}
		}
	}

	private static GlowLayout? LayoutOf(IGlowLayoutSource source, ComponentSections component, IniSection part)
	{
		if (PartLookup.Find(component.SourceOf(part), part) is not { } found)
			return null;

		var (character, name) = (component.Match.Character.Name, component.Match.Component);

		return found.Classified ? source.Find(character, name, found.Class) : source.Find(character, name);
	}

	private static void Place(SlotRun run, IniSection part, GlowLayout layout)
	{
		if (TextureFamily.Of(part) != TextureFamily.Zzmi || BindsGlow(part))
			return;

		var bound = part.Body.OfType<IniEntry>().Select(e => (Entry: e, Name: GlowName(layout, e))).Where(b => b.Name is not null && IsGlow(run, part, b.Entry)).ToList();
		if (bound.Count == 0)
			return;

		var own = new OwnTextures(run.Mod, part, [.. bound.GroupBy(b => b.Name!).Select(g => Replaced(g.Key, g.Last().Entry))]);
		var at = TextureLines.PlacementOf(run, part, TextureFamily.Zzmi);
		if (own.Clash(at) is { } slot)
		{
			run.Warning(part, MessageCode.TextureConflict, part.Name, slot);
			return;
		}

		at = own.Above(at);
		var converted = own.Convert(at, TextureFamily.Zzmi);
		var moved = bound.Where(b => !converted.Contains(b.Entry)).ToList();

		var lines = moved.Select(b => new IniEntry(TextureFamily.Zzmi.SlotKey(b.Name!), "ref " + ModAnalysis.ResourceName(b.Entry.ValueCode)));
		TextureLines.Place(run, at, [.. lines], TextureFamily.Zzmi);
		part.Body.RemoveAll(n => n is IniEntry e && moved.Any(b => b.Entry == e));

		run.Edited(part, MessageCode.GlowPlaced, moved.Count + converted.Count);
	}

	private static ReplacedSlot Replaced(string name, IniEntry line) => new(name, [ModAnalysis.ResourceName(line.ValueCode)], line);

	private static bool IsGlow(SlotRun run, IniSection part, IniEntry entry)
	{
		var resource = ModAnalysis.ResourceName(entry.ValueCode);
		if (!Register7.IsAt(entry) || Register7.Of(run, resource) is not { } verdict)
			return true;

		if (verdict == Register7Verdict.Undecided)
			run.Warning(ReportSubject.Of(part, entry), MessageCode.Register7Undecided, resource);

		return verdict == Register7Verdict.Glow;
	}

	private static string? GlowName(GlowLayout layout, IniEntry entry) =>
		SlotTexture.IsRegister(entry.Key) && SlotTexture.IsUsable(entry.Value)
			&& int.TryParse(entry.Key[4..], out var register) && layout.Slots.TryGetValue(register, out var name) ? name : null;

	private static bool BindsGlow(IniSection part) =>
		part.Walk().Any(e => TextureFamily.Zzmi.Writes(e.Entry.Key)
			&& ZzmiSlots.Named(e.Entry.Key[TextureFamily.Zzmi.Prefix.Length..]) is { } slot && ZzmiSlots.IsGlow(slot));
}
