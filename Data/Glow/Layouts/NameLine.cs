namespace ZZMI_Hub.Data.Glow.Layouts;

internal static class NameLine
{
	public static List<GlowTarget>? Resolve(string text, AssetComponents assets)
	{
		var targets = new List<GlowTarget>();

		foreach (var group in text.Split(','))
		{
			var words = group.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
			if (words.Length < 2)
				return null;

			foreach (var token in words.Skip(1))
			{
				if (assets.Resolve(words[0], token) is not { } target)
					return null;

				targets.Add(target);
			}
		}

		return targets.Distinct().ToList();
	}
}
