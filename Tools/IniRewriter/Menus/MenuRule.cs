using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Ini.Writing;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.IniRewriter.Rules;
using ZZMI_Hub.Tools.Shared.Ini.Unused;

namespace ZZMI_Hub.Tools.IniRewriter.Menus;

public sealed class MenuRule(MenuMode mode, bool removeToggleKeys = false) : IIniRule
{
	public void Apply(ModContext mod, string step, bool fix)
	{
		if (!fix || mode == MenuMode.Keep)
			return;

		var keepKeys = mode == MenuMode.Bottom || !removeToggleKeys;
		var plan = MenuPlan.Of(mod.Ini, keepKeys);
		if (plan.Menu.Count == 0 && (keepKeys || plan.ToggleKeys.Count == 0))
			return;

		if (Unsplittable(mod.Ini, plan) is { } condition)
		{
			mod.Report.Warning(step, null, MessageCode.MenuNotSeparable, condition);
			return;
		}

		NoteStates(mod, step, plan);
		var gone = (keepKeys ? plan.Menu : [.. plan.Menu, .. plan.ToggleKeys]).Where(i => mode == MenuMode.Remove || !Below(mod.Ini, i)).ToList();
		if (gone.Count == 0)
			return;

		var (sections, lines) = (gone.Count(i => !i.IsFrameLine), gone.Count(i => i.IsFrameLine));
		if (mode == MenuMode.Bottom)
		{
			MoveDown(mod.Ini, gone);
			mod.IniEdited(step, null, MessageCode.MenuMovedDown, sections, lines);
		}
		else
		{
			Remove(mod.Ini, gone);
			mod.IniEdited(step, null, MessageCode.MenuRemoved, sections, lines);
		}
	}

	private static string? Unsplittable(IniDocument ini, MenuPlan plan)
	{
		var menu = plan.Menu.ToHashSet();
		var shared = plan.Items.Where(i => i.IsFrameLine).GroupBy(i => i.Line!.Scope.FirstOrDefault()?.Block)
			.Where(g => g.Key is not null && g.Any(menu.Contains) && g.Any(plan.IsModel));

		return shared.SelectMany(g =>
		{
			var changed = plan.Items.Where(i => i.IsFrameLine && i.Section == g.First().Section && plan.IsModel(i)).SelectMany(i => i.WritesNow);
			var tested = g.Key!.Branches.SelectMany(b => IniItem.Names(ini, b.Condition ?? ""));
			return tested.Intersect(changed, StringComparer.OrdinalIgnoreCase);
		}).FirstOrDefault();
	}

	private static void NoteStates(ModContext mod, string step, MenuPlan plan)
	{
		var noted = 0;
		foreach (var declaration in plan.Items.Where(i => i.Declares is { } v && plan.Toggles.Contains(v)))
		{
			if (ToggleStates.Of(mod.Ini, declaration.Declares!) is not { } states)
				continue;

			var lines = declaration.Line!.Container;
			var written = ToggleStates.NoteAbove(declaration.Line);
			if (written?.Text.Trim() == states)
				continue;

			if (written is not null)
				lines.Remove(written);

			lines.Insert(lines.IndexOf(declaration.Line.Entry), new IniComment(" " + states));
			noted++;
		}

		if (noted > 0)
			mod.IniEdited(step, null, MessageCode.ToggleStatesNoted, noted);
	}

	private static void Remove(IniDocument ini, List<IniItem> gone)
	{
		foreach (var line in gone.Where(i => i.IsFrameLine))
			LineRemoval.Detach(line.Line!.Container, line.Line.Entry);

		foreach (var section in ini.Sections.Where(s => gone.Any(i => !i.IsFrameLine && i.Section == s)).ToList())
			SectionRemoval.RemoveUnused(ini, section);

		foreach (var section in ini.Sections)
			section.PruneEmptyBlocks();
	}

	private static void MoveDown(IniDocument ini, List<IniItem> gone)
	{
		var bottom = new List<IniSection>();
		foreach (var frame in gone.Where(i => i.IsFrameLine).GroupBy(i => i.Section))
			bottom.Add(SplitOff(frame.Key, [.. frame.Select(i => i.Line!.Entry)]));

		var sections = gone.Where(i => !i.IsFrameLine).Select(i => i.Section).ToList();
		ini.Sections.RemoveAll(sections.Contains);
		bottom.AddRange(sections);

		if (MenuBanner.Start(ini.Sections) < 0)
			bottom[0].LeadingComments.Insert(0, new IniComment(MenuBanner.Text));

		ini.Sections.AddRange(bottom);
		SetApart(ini, bottom);
	}

	private static void SetApart(IniDocument ini, IEnumerable<IniSection> moved)
	{
		foreach (var section in moved)
		{
			var at = ini.Sections.IndexOf(section);
			if (at > 0 && ini.Sections[at - 1].Body.LastOrDefault() is not IniBlank)
				ini.Sections[at - 1].Body.Add(new IniBlank());
		}
	}

	private static bool Below(IniDocument ini, IniItem item) =>
		MenuBanner.Start(ini.Sections) is var start and >= 0 && ini.Sections.IndexOf(item.Section) >= start;

	private static IniSection SplitOff(IniSection section, HashSet<IniEntry> lines)
	{
		var copy = section.Clone();
		copy.LeadingComments.Clear();
		var originals = section.Walk().ToList();
		var copies = copy.Walk().ToList();
		for (var i = 0; i < originals.Count; i++)
		{
			var gone = lines.Contains(originals[i].Entry) ? originals[i] : copies[i];
			LineRemoval.Detach(gone.Container, gone.Entry);
		}

		KeepOnlyLines(copy.Body);
		section.PruneEmptyBlocks();
		copy.PruneEmptyBlocks();
		return copy;
	}

	private static void KeepOnlyLines(List<IniNode> nodes)
	{
		var attached = false;
		for (var i = nodes.Count - 1; i >= 0; i--)
		{
			attached = nodes[i] is IniEntry || (nodes[i] is IniComment && attached);
			if (nodes[i] is IniBlank || (nodes[i] is IniComment && !attached))
				nodes.RemoveAt(i);
		}

		foreach (var branch in nodes.OfType<IniConditional>().SelectMany(b => b.Branches))
			KeepOnlyLines(branch.Body);
	}
}
