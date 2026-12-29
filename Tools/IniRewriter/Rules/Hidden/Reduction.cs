using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification.Parts;
using ZZMI_Hub.Tools.Shared.Ini.Skips;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

internal static partial class Reduction
{
	private static readonly string[] TextureRuns = ["SkinTexture", "SetTextures", "SnapshotInitialTextures", "RestoreInitialTextures"];

	[GeneratedRegex("^(vb[0-9]+|draw|drawindexed)$", RegexOptions.IgnoreCase)]
	private static partial Regex VertexKeyRegex();

	[GeneratedRegex($@"^(ib|ps-t[0-9]+|{SlotPatterns.TextureFilter}|Resource\\.+)$", RegexOptions.IgnoreCase)]
	private static partial Regex PartKeyRegex();

	public static void Apply(ModContext mod, string step, HiddenComponent component)
	{
		var owned = HiddenOwned.Trace(mod, [.. component.Blends, .. component.Parts, .. component.Vertices], component.Textures);

		var needsSkip = component.Blends.Count > 0 && !component.Blends.Any(Skips);
		var skipParts = needsSkip && component.Parts.All(PartRanges.IsComplete);

		foreach (var blend in component.Blends)
			ReduceBlend(mod, step, blend, needsSkip: !skipParts && !Skips(blend));

		foreach (var part in component.Parts)
		{
			Strip(mod, step, part, IsPartLine);

			if (skipParts)
				part.Set("handling", "skip", after: "match_index_count");
		}

		foreach (var vertices in component.Vertices)
			Strip(mod, step, vertices, IsVertexLine);

		owned.Sweep(mod, step);
	}

	private static bool Skips(IniSection section) => section.Body.OfType<IniEntry>().Any(ComponentBlend.IsSkip);

	private static void ReduceBlend(ModContext mod, string step, IniSection blend, bool needsSkip)
	{
		var removed = blend.Body.RemoveAll(node => node is IniConditional || node is IniEntry entry && !IsKept(entry));

		if (needsSkip)
			blend.Set("handling", "skip", "hash");

		if (removed > 0 || needsSkip)
			Report(mod, step, blend);
	}

	private static bool IsKept(IniEntry entry) =>
		entry.Is("hash") || entry.Key.StartsWith("match_", StringComparison.OrdinalIgnoreCase) || ComponentBlend.IsSkip(entry);

	private static void Strip(ModContext mod, string step, IniSection section, Func<IniEntry, bool> isDrawn)
	{
		var lines = section.Walk().Where(line => isDrawn(line.Entry)).ToList();

		foreach (var line in lines)
		{
			line.RemoveWithEmptyBlocks();
			EmptyTails.Trim(line);
		}

		if (lines.Count > 0)
			Report(mod, step, section);
	}

	private static bool IsVertexLine(IniEntry entry) => VertexKeyRegex().IsMatch(entry.Key);

	private static bool IsPartLine(IniEntry entry) =>
		IsVertexLine(entry) || PartKeyRegex().IsMatch(entry.Key) || entry.Is("run") && IsTextureRun(entry.ValueCode);

	private static bool IsTextureRun(string list) =>
		TextureRuns.Any(run => list.Contains(run, StringComparison.OrdinalIgnoreCase));

	private static void Report(ModContext mod, string step, IniSection section) =>
		mod.IniEdited(step, ReportSubject.Of(section), MessageCode.Dropped, "what the component draws: its index buffers are single triangles, so it is hidden");
}
