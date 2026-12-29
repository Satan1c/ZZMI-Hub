using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tools.Shared.Ini.Renames;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;

internal sealed class HiddenOwned
{
	private readonly IReadOnlyList<IniSection> _pieces;
	private readonly IReadOnlyList<IniSection> _textures;
	private readonly HashSet<IniSection> _owners;
	private readonly NameReferences _references;
	private readonly List<IniSection> _reached;

	private HiddenOwned(IReadOnlyList<IniSection> pieces, IReadOnlyList<IniSection> textures, NameReferences references, List<IniSection> reached)
	{
		_pieces = pieces;
		_textures = textures;
		_owners = [.. pieces, .. textures];
		_references = references;
		_reached = reached;
	}

	public static HiddenOwned Trace(ModContext mod, IReadOnlyList<IniSection> pieces, IReadOnlyList<IniSection> textures)
	{
		var references = new NameReferences(RelatedMods.Of(mod), new HashSet<IniSection>());
		var pool = mod.Ini.Namespace is null ? mod.Ini.Sections.Where(IsNamed).ToList() : [];

		return new HiddenOwned(pieces, textures, references, Reached(references, pool, [.. pieces, .. textures]));
	}

	public void Sweep(ModContext mod, string step)
	{
		var gone = Gone();

		foreach (var section in gone)
		{
			SectionRemoval.RemoveUnused(mod.Ini, section);
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.Dropped, $"[{section.Name}]: only hidden parts use it");
		}

		foreach (var piece in _pieces)
			DropCalls(mod, step, piece, gone);
	}

	private static bool IsNamed(IniSection section) => section.Kind is IniSectionKind.Resource or IniSectionKind.Filter or IniSectionKind.CommandList;

	private static List<IniSection> Reached(NameReferences references, List<IniSection> pool, IEnumerable<IniSection> owners)
	{
		var sources = owners.ToHashSet();
		var reached = new List<IniSection>();

		for (var grew = true; grew;)
		{
			var found = pool.Where(s => !reached.Contains(s) && references.LiveFrom(s, sources)).ToList();
			reached.AddRange(found);
			sources.UnionWith(found);
			grew = found.Count > 0;
		}

		return reached;
	}

	private List<IniSection> Gone()
	{
		var ignoring = _owners.ToHashSet();
		var gone = new List<IniSection>();

		for (var grew = true; grew;)
		{
			var dead = _reached.Where(s => !gone.Contains(s) && !_references.Live(s, ignoring: ignoring)).ToList();
			gone.AddRange(dead);
			ignoring.UnionWith(dead);
			grew = dead.Count > 0;
		}

		gone.AddRange(_textures.Where(texture => UsesOnly(texture, gone)));

		return gone;
	}

	private static bool UsesOnly(IniSection texture, List<IniSection> gone)
	{
		var bound = texture.Walk().Where("this").Select(line => ModAnalysis.ResourceName(line.Entry.ValueCode)).ToList();

		return bound.All(name => gone.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
	}

	private static void DropCalls(ModContext mod, string step, IniSection piece, List<IniSection> gone)
	{
		var calls = piece.Walk().Where("run").Where(line => gone.Any(s => s.Name.Equals(line.Entry.ValueCode.Trim(), StringComparison.OrdinalIgnoreCase)));

		foreach (var call in calls.ToList())
		{
			call.RemoveWithEmptyBlocks();
			EmptyTails.Trim(call);
			mod.IniEdited(step, ReportSubject.Of(piece, call.Entry), MessageCode.Dropped, $"`run = {call.Entry.ValueCode.Trim()}`, the command list goes");
		}
	}
}
