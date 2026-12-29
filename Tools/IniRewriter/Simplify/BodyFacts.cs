using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Tools.IniRewriter.Simplify;

internal static class BodyFacts
{
	public static bool HasContent(IEnumerable<IniNode> nodes) => nodes.Any(n => n is not (IniBlank or IniComment));

	public static bool DeclaresLocal(IEnumerable<IniNode> nodes) => Entries(nodes).Any(IsLocal);

	public static bool IsLocal(IniEntry entry) => entry.Modifiers.Contains("local", StringComparer.OrdinalIgnoreCase);

	public static string NameOf(string variable) => variable.TrimStart('$').Split('\\')[^1].Split('[')[0];

	public static bool MayAssign(IEnumerable<IniNode> nodes, ISet<string> variables) =>
		Entries(nodes).Any(e => e.Is("run") || e.Is("checktextureoverride") || (e.Key.StartsWith('$') && variables.Contains(NameOf(e.Key))));

	public static bool SameLine(IniEntry a, IniEntry b) =>
		a.Key.Equals(b.Key, StringComparison.OrdinalIgnoreCase)
		&& a.Modifiers.SequenceEqual(b.Modifiers, StringComparer.OrdinalIgnoreCase)
		&& a.ValueCode.Trim().Equals(b.ValueCode.Trim(), StringComparison.OrdinalIgnoreCase);

	public static List<IniNode> CommentsOf(IEnumerable<IniBranch> branches) =>
		[.. Nodes(branches.SelectMany(b => b.Body)).OfType<IniComment>()];

	private static IEnumerable<IniEntry> Entries(IEnumerable<IniNode> nodes) => Nodes(nodes).OfType<IniEntry>();

	private static IEnumerable<IniNode> Nodes(IEnumerable<IniNode> nodes) =>
		nodes.SelectMany(n => n is IniConditional block ? [n, .. Nodes(block.Branches.SelectMany(b => b.Body))] : new[] { n });
}
