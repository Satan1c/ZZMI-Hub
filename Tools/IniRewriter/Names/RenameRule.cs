using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Rules;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.IniRewriter.Names;

internal sealed class RenameRule(FixerIndex? index, RenameOptions options) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (mod.Ini.Namespace is not null)
		{
			KeepNamespaced(mod, step, new KnownHashes([mod], index));
			ReportUnnamed(mod, step, Plan(mod, RelatedMods.Of(mod)));
			return;
		}

		var related = RelatedMods.Of(mod);
		var plan = Plan(mod, related);

		while (fix && plan.Renames.Count > 0)
		{
			SectionRenames.Apply(mod, step, plan.Renames, related, MessageCode.Renamed);
			plan = Plan(mod, related);
		}

		ReportUnnamed(mod, step, plan);

		if (!fix)
			Advise(mod, step, plan);
	}

	private RenamePlan Plan(ModContext mod, List<ModContext> related)
	{
		var fingerprint = index is null ? null : ModFingerprint.Of(mod, index);

		return RenamePlan.Build(mod, fingerprint, options, new KnownHashes(related, index), related.SelectMany(m => m.Ini.Sections).Select(s => s.Name));
	}

	private void KeepNamespaced(ModContext mod, string step, KnownHashes known)
	{
		if (RenamePlan.Candidates(mod.Ini, options, known).Count > 0)
			mod.Report.Info(step, null, MessageCode.NamespaceNamesKept);
	}

	private static void ReportUnnamed(ModContext mod, string step, RenamePlan plan)
	{
		foreach (var section in plan.Unnamed)
			mod.Report.Detail(step, ReportSubject.Of(section), MessageCode.NoReadableName);
	}

	private static void Advise(ModContext mod, string step, RenamePlan plan)
	{
		foreach (var (section, name) in plan.Renames)
			mod.Report.Info(step, ReportSubject.Of(section), MessageCode.RenameAdvised, name);
	}
}
