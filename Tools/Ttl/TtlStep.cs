using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.Ttl;

public sealed class TtlStep(bool fix) : IModStep
{
	public string Name => ToolIds.Ttl;

	public void Apply(ModContext mod)
	{
		if (fix)
			Convert(mod);
		else
			Preview(mod);
	}

	private void Convert(ModContext mod)
	{
		foreach (var section in mod.Ini.OfKind(IniSectionKind.CustomShader).Where(TtlShaders.IsCandidate).ToList())
		{
			var calls = TtlCalls.To(mod.Ini, section);
			if (calls.Count > 0)
				Convert(mod, section, calls);
		}
	}

	private void Convert(ModContext mod, IniSection section, List<ScopedEntry> calls)
	{
		var about = ReportSubject.Of(section);
		if (TtlShaders.Read(section, out var problem) is not { } shader)
		{
			mod.Report.Add(ReportLevel.Warning, Name, problem!, about);
			return;
		}

		foreach (var call in calls)
			TtlCalls.Rewrite(call, shader);

		mod.IniEdited(Name, about, MessageCode.TtlConverted, shader.Alpha, calls.Count);

		if (TtlCalls.IsStillUsed(mod, section))
			return;

		SectionRemoval.Remove(mod.Ini, section);
		mod.IniEdited(Name, about, MessageCode.Dropped, $"[{section.Name}]");
	}

	private void Preview(ModContext mod)
	{
		var copy = new ModContext(mod.Workspace, mod.IniPath, mod.Ini.CopyForPreview());
		Convert(copy);

		foreach (var converted in copy.Report.Entries.Where(e => e.Code == MessageCode.TtlConverted))
			mod.Report.Info(Name, converted.Subject, MessageCode.TtlConvertible);

		foreach (var entry in copy.Report.Entries.Where(e => e.Level != ReportLevel.Change))
			mod.Report.AddMissing(entry);
	}
}
