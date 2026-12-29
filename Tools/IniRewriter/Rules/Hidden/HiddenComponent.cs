using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

internal sealed record HiddenComponent(
	IReadOnlyList<IniSection> Blends,
	IReadOnlyList<IniSection> Parts,
	IReadOnlyList<IniSection> Vertices,
	IReadOnlyList<IniSection> Textures);
