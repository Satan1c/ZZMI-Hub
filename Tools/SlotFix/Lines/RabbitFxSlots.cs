using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class RabbitFxSlots
{
	public static void Run(SlotRun run)
	{
		foreach (var section in run.Ini.OfKind(IniSectionKind.TextureOverride))
		{
			var entries = section.Walk().ToList();
			if (!SetsTextures(entries))
				continue;

			if (Obstacle(entries) is var (code, line))
				run.Info(ReportSubject.Of(section), code, line);
			else
				Convert(run, section, entries);
		}
	}

	private static bool SetsTextures(List<ScopedEntry> entries) =>
		entries.Any(e => TextureFamily.RabbitFx.SlotOf(e.Entry.Key) is not null) && entries.Any(e => TextureFamily.RabbitFx.IsRun(e.Entry));

	private static (MessageCode Code, string Line)? Obstacle(List<ScopedEntry> entries)
	{
		var slots = entries.Select(e => TextureFamily.RabbitFx.SlotOf(e.Entry.Key)).OfType<string>().ToHashSet();

		if (entries.FirstOrDefault(e => MentionsRabbitFx(e) && !IsBase(e)) is { } other)
			return (MessageCode.RabbitFxLeft, other.Entry.ToString());

		var twice = entries.FirstOrDefault(e => TextureFamily.Zzmi.SlotOf(e.Entry.Key) is { } slot && slots.Contains(slot));

		return twice is null ? null : (MessageCode.RabbitFxLeftSlot, twice.Entry.ToString());
	}

	private static bool MentionsRabbitFx(ScopedEntry entry) =>
		entry.Entry.Key.Contains("RabbitFX", StringComparison.OrdinalIgnoreCase)
		|| entry.Entry.ValueCode.Contains("RabbitFX", StringComparison.OrdinalIgnoreCase);

	private static bool IsBase(ScopedEntry entry) =>
		TextureFamily.RabbitFx.SlotOf(entry.Entry.Key) is not null || TextureFamily.RabbitFx.IsRun(entry.Entry);

	private static void Convert(SlotRun run, IniSection section, List<ScopedEntry> entries)
	{
		foreach (var line in entries)
		{
			if (TextureFamily.RabbitFx.SlotOf(line.Entry.Key) is { } slot)
				line.Entry.Key = TextureFamily.Zzmi.SlotKey(slot);
		}

		foreach (var line in entries.Where(e => TextureFamily.RabbitFx.IsRun(e.Entry)))
			ReplaceRun(line);

		run.Edited(section, MessageCode.RabbitFxConverted);
	}

	private static void ReplaceRun(ScopedEntry line)
	{
		if (line.Container.OfType<IniEntry>().Any(TextureFamily.Zzmi.IsRun))
			line.Container.Remove(line.Entry);
		else
			line.Entry.Value = TextureFamily.Zzmi.Run;
	}
}
