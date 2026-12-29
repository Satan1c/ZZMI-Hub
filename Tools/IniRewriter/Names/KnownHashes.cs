using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.IniRewriter.Names;

internal sealed class KnownHashes(IEnumerable<ModContext> mods, FixerIndex? index)
{
	private readonly HashSet<string> _used = new(
		mods.SelectMany(m => m.Ini.Sections).Select(s => s.Setting("hash")).OfType<string>().Select(h => h.Trim()),
		StringComparer.OrdinalIgnoreCase);

	public bool Contains(string hash) => _used.Contains(hash) || index?.Find(hash).Count > 0;
}
