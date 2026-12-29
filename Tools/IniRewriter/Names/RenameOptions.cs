using ZZMI_Hub.Tools.IniRewriter.Names.Style;

namespace ZZMI_Hub.Tools.IniRewriter.Names;

internal readonly record struct RenameOptions(bool Sections, bool Resources, NameStyle Style)
{
	public static readonly RenameOptions Default = new(true, true, NameStyle.Joined);
}
