using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

public static partial class MenuBanner
{
	public const string Text = " Menu, safe to remove --------------";

	[GeneratedRegex(@"^\s*Menu,\s*safe\s+to\s+remove\s*-{3,}\s*$", RegexOptions.IgnoreCase)]
	private static partial Regex BannerRegex();

	public static int Start(IReadOnlyList<IniSection> sections)
	{
		for (var i = 0; i < sections.Count; i++)
		{
			if (sections[i].LeadingComments.Any(IsBanner))
				return i;
			if (sections[i].Body.Any(IsBanner))
				return i + 1 < sections.Count ? i + 1 : -1;
		}

		return -1;
	}

	private static bool IsBanner(IniNode node) => node is IniComment comment && BannerRegex().IsMatch(comment.Text);
}
