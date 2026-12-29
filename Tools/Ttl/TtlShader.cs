using System.Globalization;
using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.Ttl;

internal sealed record TtlShader(string Alpha, int Count, int Start, int Base)
{
	private const string Variable = @"$\TTL\";

	public IEnumerable<IniEntry> Lines()
	{
		yield return new IniEntry(Variable + "alpha", Alpha);
		yield return new IniEntry(Variable + "_1", Count.ToString(CultureInfo.InvariantCulture));
		yield return new IniEntry(Variable + "_2", Start.ToString(CultureInfo.InvariantCulture));

		if (Base != 0)
			yield return new IniEntry(Variable + "_3", Base.ToString(CultureInfo.InvariantCulture));
	}
}
