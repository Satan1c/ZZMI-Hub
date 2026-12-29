using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Mods.Install;

public static class ZzmiGlobals
{
	private static readonly string[] Seeded =
	[
		@"$\ShaderFixes\notification_timeout",

		@"$\TTL\alpha",
		@"$\TTL\_1",
		@"$\TTL\_2",
		@"$\TTL\_3",
	];

	private static readonly FrozenSet<string> _names = Seeded.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<string> Namespaces = new(Seeded.Select(name => name[2..name.LastIndexOf('\\')]), StringComparer.OrdinalIgnoreCase);

	public static bool IsKnownNamespace(string space) => Namespaces.Contains(space);

	public static bool IsKnown(string name, string ownNamespace) =>
		_names.Contains(name) || (ownNamespace.Length > 0 && name.Length > 0 && name[0] == '$' && _names.Contains($"$\\{ownNamespace}\\{name[1..]}"));
}
