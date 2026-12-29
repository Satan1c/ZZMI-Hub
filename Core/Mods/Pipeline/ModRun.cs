namespace ZZMI_Hub.Core.Mods.Pipeline;

public sealed record ModRun(IReadOnlyList<ModContext> Mods, Func<IReadOnlyList<ModContext>, IEnumerable<ModContext>> Steps);
