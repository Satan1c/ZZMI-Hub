using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Identification.Textures;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.HashUpdater;

public sealed class SharedTextureOverrides(SharedTextures shared, string step, bool slotfixFollows)
{
	public bool Handle(ModContext mod, OverrideMatch match, ComponentSnapshot? latest)
	{
		var section = match.Override.Section;
		var current = match.Override.Hash!;

		var updated = latest is null ? null : ComponentHashes.Of(latest, match.Ref);

		var sharedHash = new[] { updated, current }.FirstOrDefault(h => h is not null && shared.IsShared(h));
		if (sharedHash is null)
			return false;

		if (slotfixFollows)
			return true;

		if (IsPlacementOnly(section))
		{
			CommentOut(mod, section, sharedHash);
			return true;
		}

		if (updated is not null && !updated.Equals(current, StringComparison.OrdinalIgnoreCase))
			mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.TextureHashShared, sharedHash, shared.Characters(sharedHash), current);

		return true;
	}

	private void CommentOut(ModContext mod, IniSection section, string sharedHash)
	{
		var subject = ReportSubject.Of(section);

		CommentedSections.Apply(mod.Ini, [section], SharedTextureNote.Text);
		mod.IniEdited(step, subject, MessageCode.SharedTextureCommentedOut);
		mod.Report.Warning(step, subject, MessageCode.SharedTextureNotShown, sharedHash, shared.Characters(sharedHash));
	}

	private static bool IsPlacementOnly(IniSection section) =>
		section.Body.All(IsPlacement) && section.Body.OfType<IniEntry>().Any(e => e.Is("this"));

	private static bool IsPlacement(IniNode node) => node switch
	{
		IniBlank or IniComment => true,
		IniEntry { Modifiers.Count: 0 } entry => entry.Is("hash") || entry.Is("match_priority") || IsResourcePlacement(entry),
		_ => false,
	};

	private static bool IsResourcePlacement(IniEntry entry) =>
		entry.Is("this") && WithoutRef(entry.ValueCode.Trim()).StartsWith("Resource", StringComparison.OrdinalIgnoreCase);

	private static string WithoutRef(string value) =>
		value.StartsWith("ref", StringComparison.OrdinalIgnoreCase) && value.Length > 3 && char.IsWhiteSpace(value[3])
			? value[3..].TrimStart()
			: value;
}
