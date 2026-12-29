using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.DhashFilter.Textures;

namespace ZZMI_Hub.Tools.DhashFilter.Calls;

internal readonly record struct ListUse(ModContext Holder, string Name, bool Assigns);

internal sealed record ListUses(IReadOnlyList<ListUse> Leaving, IReadOnlyList<ListUse> Unusual)
{
	public const string AssigningKey = "=";

	public static ListUses Of(NamespaceCache group)
	{
		var own = group.Members.Select(member => member.Ini).ToHashSet();
		var leaving = new List<ListUse>();
		var unusual = new List<ListUse>();

		foreach (var member in group.Members)
		{
			foreach (var (name, line, assigns) in member.Ini.Walk().SelectMany(Names))
			{
				var use = new ListUse(member, name, assigns);

				if (member.ResolveSection(name) is not { } found || !own.Contains(found.Document))
					leaving.Add(use);
				else if (!IsPlainRun(line))
					unusual.Add(use);
			}
		}

		return new ListUses(leaving, unusual);
	}

	public static IEnumerable<string> KeysOf(NamespaceCache group) => group.Feature(Of).Leaving.SelectMany(use =>
		new[] { use.Name, ListNames.Local(use.Name) }.Concat(use.Assigns ? [AssigningKey] : []));

	private static IEnumerable<(string Name, ScopedEntry Line, bool Assigns)> Names(ScopedEntry line)
	{
		var value = ModAnalysis.ResourceName(line.Entry.ValueCode).Trim();

		if (line.Entry.Is("run") || IsList(value))
			yield return (value, line, false);

		if (IsList(line.Entry.Key))
			yield return (line.Entry.Key, line, true);
	}

	private static bool IsPlainRun(ScopedEntry line) =>
		line.Entry.Is("run") && !TextureKeys.IsPost(line.Entry) && line.Section.Kind.IsCommandList();

	private static bool IsList(string name) => IniSectionKinds.Classify(name) == IniSectionKind.CommandList;
}
