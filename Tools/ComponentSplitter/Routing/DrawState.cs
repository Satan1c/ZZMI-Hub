namespace ZZMI_Hub.Tools.ComponentSplitter.Routing;

internal sealed record DrawState(IReadOnlySet<string> Taken, IReadOnlySet<string> NotTaken);
