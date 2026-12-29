using ZZMI_Hub.Core.Ini;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Style;

internal static class KindPrefixes
{
	public const string Override = "TextureOverride";
	public const string Resource = "Resource";
	public const string CommandList = "CommandList";
	private static readonly string[] Renamed = [Override, Resource, CommandList];

	public static string? Of(string sectionName) =>
		IniSectionKinds.Prefix(sectionName) is { } prefix
			? Renamed.FirstOrDefault(r => r.Equals(prefix, StringComparison.OrdinalIgnoreCase))
			: null;
}
