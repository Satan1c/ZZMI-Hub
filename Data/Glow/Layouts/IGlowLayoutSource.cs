namespace ZZMI_Hub.Data.Glow.Layouts;

public interface IGlowLayoutSource
{
	IReadOnlyList<UnresolvedGlowName> Unresolved { get; }

	IReadOnlyList<GlowTarget> Ambiguous { get; }

	GlowLayout? Find(string character, string component, string part);

	GlowLayout? Find(string character, string component);
}
