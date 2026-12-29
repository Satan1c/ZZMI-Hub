using System.Buffers;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Lines;

public sealed class KeyTypoRule : IIniRule
{
	private const int MinLength = 4;

	private static readonly SearchValues<char> PlainWordCharacters =
		SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_");

	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix)
			return;

		var corrected = 0;
		foreach (var scoped in mod.Ini.Walk())
		{
			if (Correction(scoped) is not { } key)
				continue;

			scoped.Entry.Respell(key);
			corrected++;
		}

		if (corrected > 0)
			mod.IniEdited(step, null, MessageCode.KeysCorrected, corrected);
	}

	private static string? Correction(ScopedEntry scoped)
	{
		var key = scoped.Entry.Key;
		if (scoped.Entry.Value is null || key.Length < MinLength || !IsPlainWord(key) || KnownKeys.IsKnownAnywhere(key))
			return null;

		return Nearest(key, KnownKeys.For(scoped.Section.Kind)) is { } known ? KeyNames.Canonical(known) : null;
	}

	public static string? Nearest(string key, IReadOnlyList<string> known)
	{
		var near = known.Where(candidate => OneLetterApart(key, candidate)).ToList();

		return near.Count == 1 ? near[0] : null;
	}

	private static bool IsPlainWord(string key) => !key.AsSpan().ContainsAnyExcept(PlainWordCharacters);

	private static bool OneLetterApart(string a, string b)
	{
		if (Math.Abs(a.Length - b.Length) > 1)
			return false;

		var (shorter, longer) = a.Length <= b.Length ? (a, b) : (b, a);
		var at = 0;
		while (at < shorter.Length && char.ToLowerInvariant(shorter[at]) == char.ToLowerInvariant(longer[at]))
			at++;

		if (at == shorter.Length)
			return longer.Length > shorter.Length;

		var shorterRest = shorter.Length == longer.Length ? shorter[(at + 1)..] : shorter[at..];

		return shorterRest.Equals(longer[(at + 1)..], StringComparison.OrdinalIgnoreCase);
	}
}
