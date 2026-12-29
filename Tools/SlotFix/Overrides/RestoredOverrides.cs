using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.SlotFix.Overrides;

internal sealed class RestoredOverrides
{
	private readonly ModContext _mod;
	private readonly IniDocument _ini;
	private readonly RestoredResources _resources;
	private readonly List<NotedBlock> _blocks = [];

	private RestoredOverrides(ModContext mod) => (_mod, _ini, _resources) = (mod, mod.Ini, new RestoredResources(mod));

	public static RestoredOverrides Restore(ModContext mod)
	{
		var restored = new RestoredOverrides(mod);

		foreach (var holder in NotedBlocks.Holders(mod.Ini))
			restored.RestoreIn(holder);

		restored._resources.Restore([.. restored._blocks.Select(b => b.Section)]);

		restored.NoteEdit();

		return restored;
	}

	public void Settle()
	{
		var converted = new HashSet<IniNode>(ReferenceEqualityComparer.Instance);

		foreach (var block in _blocks)
		{
			if (_ini.Sections.Contains(block.Section))
				_ini.Sections.Remove(block.Section);
			else
				converted.UnionWith(block.Nodes);
		}

		foreach (var holder in NotedBlocks.Holders(_ini))
			holder.RemoveAll(converted.Contains);

		_resources.Settle();
		NoteEdit();
	}

	private void NoteEdit()
	{
		if (_blocks.Count > 0)
			_mod.IniEditedSilently();
	}

	private void RestoreIn(List<IniNode> holder)
	{
		var previous = NotedBlocks.Owner(_ini, holder);

		foreach (var block in NotedBlocks.In(holder, SharedTextureNote.Text))
		{
			NotedBlocks.InsertAfter(_ini, previous, block.Section);
			_blocks.Add(block);
			previous = block.Section;
		}
	}
}
