using System.Text;
using ZZMI_Hub.Tools.Shared.Identification.Matching;

namespace ZZMI_Hub.Tools.Shared.Planning;

public static class Naming
{
	private const string OverridePrefix = "TextureOverride";
	private const string BlendSuffix = "Blend";

	public static string ComponentStem(ComponentMatch match) => WordStem(match.Character.Name) + WordStem(match.Component);

	private static string WordStem(string text)
	{
		var result = new StringBuilder();
		var first = true;
		foreach (var c in text)
		{
			if (!char.IsAsciiLetterOrDigit(c))
			{
				first = true;
				continue;
			}

			result.Append(first ? char.ToUpperInvariant(c) : c);
			first = false;
		}

		return result.ToString();
	}

	public static string ForTarget(string name, string oldComponent, string target)
	{
		if (oldComponent.Equals(target, StringComparison.OrdinalIgnoreCase))
			return name;

		var at = name.LastIndexOf(oldComponent, StringComparison.OrdinalIgnoreCase);
		return at >= 0 ? name[..at] + target + name[(at + oldComponent.Length)..] : name + target;
	}

	public static string ForPart(string name, string oldClass, string newClass)
	{
		var suffix = name.EndsWith(BlendSuffix, StringComparison.Ordinal) ? BlendSuffix : "";
		var stem = name[..^suffix.Length];

		return (stem.EndsWith(oldClass, StringComparison.Ordinal) ? stem[..^oldClass.Length] : stem) + newClass + suffix;
	}

	public static string Derive(string prefix, string overrideName) =>
		prefix + overrideName[OverridePrefix.Length..].Replace(' ', '.');

	public static string Unique(string name, Func<string, bool> taken)
	{
		var candidate = name;
		for (var i = 2; taken(candidate); i++)
			candidate = $"{name}{i}";

		return candidate;
	}
}
