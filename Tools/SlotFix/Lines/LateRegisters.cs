using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class LateRegisters
{
	private const string Noise = "ps-t2";

	public static bool IsNoise(string register) => register.Equals(Noise, StringComparison.OrdinalIgnoreCase);

	public static void Run(SlotRun run)
	{
		foreach (var part in run.Ini.OfKind(IniSectionKind.TextureOverride).ToList())
			Section(run, part);
	}

	public static bool Spares(IniSection part, ScopedEntry check)
	{
		if (TextureLines.SetTexturesRun(part) is not { } setTextures)
			return false;

		var top = check.IsConditional ? check.Scope[0].Block : (IniNode)check.Entry;
		return !check.IsConditional || part.Body.IndexOf(top) > part.Body.IndexOf(setTextures);
	}

	private static void Section(SlotRun run, IniSection part)
	{
		var moved = Movable(part);
		if (moved.Count == 0)
			return;

		var subject = ReportSubject.Of(part, moved.Select(m => m.Line));
		if (!run.Options.Fix)
		{
			run.Info(subject, MessageCode.TextureRegistersMoved, moved.Count);
			return;
		}

		IniNodes.MoveAfter(part.Body, moved, TextureLines.SetTexturesRun(part)!);
		run.Edited(subject, MessageCode.TextureRegistersMoved, moved.Count);
	}

	private static List<IniNode> Movable(IniSection part)
	{
		if (TextureLines.SetTexturesRun(part) is not { } setTextures)
			return [];

		return [.. part.Body.Take(part.Body.IndexOf(setTextures)).OfType<IniEntry>().Where(IsNoiseLine)];
	}

	private static bool IsNoiseLine(IniEntry entry) =>
		entry.Is(Noise) || entry.Is("checktextureoverride") && IsNoise(entry.ValueCode.Trim());
}
