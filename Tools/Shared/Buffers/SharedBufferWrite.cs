using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public static class SharedBufferWrite
{
	public static WriteOutcome Write(ModContext mod, string step, IniSection section, string path, byte[] data)
	{
		var outcome = mod.Files.WriteShared(path, data);
		if (outcome == WriteOutcome.Conflict)
			WarnLeft(mod, step, section, path);

		return outcome;
	}

	public static (IniSection Section, WriteOutcome Outcome)? Place(ModContext mod, string step, BufferUser? user, ResourceInfo resource, byte[] data)
	{
		var path = resource.FullPath!;
		var outcome = mod.Files.Claim(path, data);
		if (outcome == WriteOutcome.Held && OwnCopy.Move(mod, step, user, resource, data))
			return (resource.Section, WriteOutcome.Written);

		if (outcome is WriteOutcome.Written or WriteOutcome.AlreadyWritten)
			return (resource.Section, outcome);

		if (user is not null && OwnCopy.Make(mod, step, user, resource, data) is { } section)
			return (section, WriteOutcome.Written);

		WarnLeft(mod, step, resource.Section, path);
		return null;
	}

	public static void KeepOthers(
		ModContext mod,
		string step,
		ModFingerprint fingerprint,
		IEnumerable<(ComponentPlan Plan, ComponentResources Resources)> components,
		BufferRole role,
		IReadOnlySet<(ComponentPlan Plan, ResourceInfo Resource)> converted)
	{
		foreach (var (plan, resources) in components)
			foreach (var resource in resources.Of(role).Where(r => !converted.Contains((plan, r))))
				Keep(mod, step, BufferUser.Of(fingerprint, plan.Match, resources), resource);
	}

	private static void Keep(ModContext mod, string step, BufferUser user, ResourceInfo resource)
	{
		if (resource.FullPath is not { } path || !mod.Files.Exists(path) || mod.Files.Keep(path))
			return;

		if (OwnCopy.Make(mod, step, user, resource, mod.Files.ReadBeforeStep(path)) is null)
			WarnLeft(mod, step, resource.Section, path);
	}

	public static void WarnLeft(ModContext mod, string step, IniSection section, string path) =>
		mod.Report.Warning(step, ReportSubject.Of(section), MessageCode.BufferConvertedDifferently, Path.GetFileName(path));
}
