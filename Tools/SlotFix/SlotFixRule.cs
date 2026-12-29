using System.Collections.Frozen;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix;

internal static partial class SlotFixRule
{
	private static readonly FrozenSet<string> Aliases =
		FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "D", "N", "L", "M", "G", "G2", "G3", "W", "W2", "W3");

	[GeneratedRegex(@"^Resource\\ZZMI\\(?<name>[^\\]+)$", RegexOptions.IgnoreCase)]
	private static partial Regex TextureRegex();

	public static void Apply(ModContext mod, string step, bool fix)
	{
		var entries = mod.Ini.Walk().Where(e => e.Section.Kind.IsCommandList()).ToList();
		var textures = entries.Where(IsTexture).ToList();
		if (textures.Count == 0)
			return;

		var runs = entries.Where(IsSetTextures).Select(e => e.Entry.ValueCode.Trim()).ToList();
		var setTex = runs.Any(r => r.Equals(ZzmiSlotFix.SetTex, StringComparison.OrdinalIgnoreCase));
		foreach (var texture in textures)
		{
			var about = ReportSubject.Of(texture.Section, texture.Entry);
			if (IsAlias(texture) && !setTex)
				mod.Report.Warning(step, about, MessageCode.SlotFixAliasNotRun, texture.Entry.Key);
			else if (runs.Count == 0)
				mod.Report.Warning(step, about, MessageCode.SlotFixNotRun, texture.Entry.Key);

			if (Copies(texture.Entry.ValueCode))
				PassByReference(mod, step, texture, about, fix);
		}

		foreach (var late in SetAfterLastRun(entries))
			mod.Report.Warning(step, ReportSubject.Of(late.Section, late.Entry), MessageCode.SlotFixSetAfterRun, late.Entry.Key);
	}

	private static void PassByReference(ModContext mod, string step, ScopedEntry texture, ReportSubject about, bool fix)
	{
		if (!fix)
		{
			mod.Report.Warning(step, about, MessageCode.SlotFixCopies, texture.Entry.Key);
			return;
		}

		texture.Entry.Value = "ref " + texture.Entry.Value!.TrimStart();
		mod.IniEdited(step, about, MessageCode.SlotFixRefAdded, texture.Entry.Key);
	}

	private static IEnumerable<ScopedEntry> SetAfterLastRun(List<ScopedEntry> entries) =>
		entries.GroupBy(e => e.Section).SelectMany(section =>
		{
			var list = section.ToList();
			var last = list.FindLastIndex(IsSetTextures);
			return last < 0 ? [] : list.Skip(last + 1).Where(IsTexture);
		});

	private static bool IsTexture(ScopedEntry entry) => TextureRegex().IsMatch(entry.Entry.Key);

	private static bool IsAlias(ScopedEntry entry) => Aliases.Contains(TextureRegex().Match(entry.Entry.Key).Groups["name"].Value);

	private static bool IsSetTextures(ScopedEntry entry) => ZzmiSlotFix.IsSetTextures(entry.Entry);

	private static bool Copies(string value) => value.TrimStart().StartsWith("Resource", StringComparison.OrdinalIgnoreCase);
}
