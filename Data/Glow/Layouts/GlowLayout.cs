namespace ZZMI_Hub.Data.Glow.Layouts;

public sealed record GlowLayout(GlowTarget Target, IReadOnlyDictionary<int, string> Slots);
