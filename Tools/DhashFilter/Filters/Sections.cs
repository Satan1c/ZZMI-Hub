using System.Globalization;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.DhashFilter.Filters;

internal sealed class Sections(ModContext mod)
{
	private const string FormatKey = "match_format";
	private const string DhashKey = "match_dhash";
	private const string ConfidenceKey = "match_confidence";

	private readonly Dictionary<IniSection, IniSection> _lastAfter = [];

	public string NameFor(IniSection user, FilterTarget target)
	{
		var ini = mod.OwnerOf(user).Ini;
		if (ini.OfKind(IniSectionKind.Filter).FirstOrDefault(filter => Finds(filter, target.Original)) is { } existing)
			return existing.Name;

		var filter = Create(target);
		ini.InsertAfter(_lastAfter.GetValueOrDefault(user, user), filter);
		_lastAfter[user] = filter;

		return filter.Name;
	}

	private IniSection Create(FilterTarget target)
	{
		var (drawn, role, original) = target;
		var name = TextureKeys.FilterPrefix + Naming.ComponentStem(drawn.Match) + drawn.Part.Class + role;
		var filter = new IniSection(Naming.Unique(name, taken => mod.NamespaceGroup.Any(member => member.Ini.Find(taken) is not null)));

		if (original.Format is { } format)
			filter.Body.Add(new IniEntry(FormatKey, format));

		filter.Body.Add(new IniEntry(DhashKey, DhashText.Of(original.Dhash)));
		filter.Body.Add(new IniEntry(ConfidenceKey, Matching.ConfidenceText));

		return filter;
	}

	private bool Finds(IniSection filter, Original original) =>
		DhashText.TryParse(filter.Value(DhashKey)?.Trim(), out var dhash) && dhash == original.Dhash
		&& string.Equals(filter.Value(FormatKey)?.Trim(), original.Format, StringComparison.OrdinalIgnoreCase)
		&& float.TryParse(filter.Value(ConfidenceKey), NumberStyles.Float, CultureInfo.InvariantCulture, out var confidence)
		&& confidence.Equals(Matching.Confidence)
		&& mod.ResolveSection(filter.Name)?.Section == filter;
}
