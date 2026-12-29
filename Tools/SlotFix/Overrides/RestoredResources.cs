using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Renames;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal sealed class RestoredResources(ModContext mod)
{
	private readonly List<IniSection> _restored = [];

	public void Restore(IReadOnlyCollection<IniSection> overrides)
	{
		var users = overrides.ToHashSet();

		while (Needed(users) is { } block)
		{
			PutBack(block, overrides);
			_restored.Add(block.Section);
			users.Add(block.Section);
		}
	}

	public void Settle()
	{
		var unused = new HashSet<IniSection>();
		while (_restored.Find(r => !unused.Contains(r) && !new NameReferences([mod], unused).Live(r)) is { } resource)
			unused.Add(resource);

		CommentedSections.Apply(mod.Ini, unused, UnusedResourceNote.Text);
	}

	private NotedBlock? Needed(HashSet<IniSection> users)
	{
		var references = new NameReferences([mod], new HashSet<IniSection>());

		return NotedBlocks.Holders(mod.Ini)
			.SelectMany(holder => NotedBlocks.In(holder, UnusedResourceNote.Text))
			.FirstOrDefault(block => mod.Ini.Find(block.Section.Name) is null && references.LiveFrom(block.Section, users));
	}

	private void PutBack(NotedBlock block, IReadOnlyCollection<IniSection> overrides)
	{
		var holder = NotedBlocks.Holders(mod.Ini).First(h => h.Contains(block.Nodes[0]));
		var previous = NotedBlocks.Owner(mod.Ini, holder);

		var at = holder.IndexOf(block.Nodes[0]);
		var before = holder[..at];
		var after = holder[(at + block.Nodes.Count(n => n is IniComment))..];
		holder.Clear();

		var isEpilogue = holder == mod.Ini.Epilogue;
		var lasting = mod.Ini.Sections.LastOrDefault(s => !overrides.Contains(s));
		(isEpilogue ? lasting?.Body ?? mod.Ini.Preamble : holder).AddRange(before);
		(isEpilogue ? holder : block.Section.Body).AddRange(after);

		NotedBlocks.InsertAfter(mod.Ini, previous, block.Section);
	}
}
