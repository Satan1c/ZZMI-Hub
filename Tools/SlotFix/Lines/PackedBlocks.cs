using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.SlotFix.Lines;

internal static class PackedBlocks
{
	private const string OverridePrefix = "TextureOverride";

	public static void Run(SlotRun run, List<ComponentSections> components)
	{
		var blocks = TextureBlock.Sections(run.Ini).Select(s => TextureBlock.Of(s)!)
			.Select(Packable).OfType<PackableBlock>();
		var shared = blocks.GroupBy(b => Signature(run, b.Block)).Where(g => g.Count() > 1).ToList();

		foreach (var group in shared)
		{
			var stem = $"CommandList{Prefix(group, components)}Textures";
			Share(run, group, Naming.Unique(stem, name => run.Mod.ResolveSection(name) is not null));
		}
	}

	private static PackableBlock? Packable(TextureBlock block)
	{
		var distinct = block.Lines.Select(l => l.Slot).Distinct().Count() == block.Lines.Count;
		if (block.Conditional || block.Lines.Count == 0 || !distinct)
			return null;

		if (block.Section.Walk().Where("checktextureoverride").Any(e => LateRegisters.IsNoise(e.Entry.ValueCode.Trim())))
			return null;

		var body = block.Section.Body;
		if (block.Lines.Any(l => !IsReference(l)))
			return null;

		var entries = block.Lines.Select(l => l.Entry).ToList();
		var first = body.IndexOf(entries[0]);
		var commands = body.Skip(first).Where(n => n is not (IniComment or IniBlank)).Take(entries.Count + 1).ToList();

		if (commands.LastOrDefault() is not IniEntry call || !TextureFamily.Zzmi.IsRun(call)
			|| !commands.Take(entries.Count).SequenceEqual(entries) || entries.Append(call).Any(e => e.Modifiers.Count > 0))
			return null;

		return new PackableBlock(block, call);
	}

	private static bool IsReference(BlockLine line)
	{
		var tokens = line.Entry.ValueCode.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		return tokens.Length == 2 && tokens[0].Equals("ref", StringComparison.OrdinalIgnoreCase)
			&& tokens[1].Equals(line.Resource, StringComparison.OrdinalIgnoreCase);
	}

	private static string Signature(SlotRun run, TextureBlock block) =>
		string.Join('|', block.Lines.Select(l => $"{l.Slot}={run.Contents.Of(l.Resource)}"));

	private static void Share(SlotRun run, IEnumerable<PackableBlock> group, string name)
	{
		var blocks = group.ToList();
		var list = List(blocks[0], name);
		var anchor = blocks[^1].Block.Section;
		IniNodes.MoveTail(anchor, list);
		run.Ini.InsertAfter(anchor, list);

		foreach (var packed in blocks)
		{
			var (block, call) = packed;
			var body = block.Section.Body;
			var first = body.IndexOf(block.Lines[0].Entry);
			body.RemoveAll(n => n == call || block.Lines.Any(l => l.Entry == n));
			body.Insert(first, new IniEntry("run", name));
			run.Edited(block.Section, MessageCode.TexturesPacked, name);
		}
	}

	private static IniSection List(PackableBlock packed, string name)
	{
		var list = new IniSection(name);
		list.Body.AddRange(packed.Block.Lines.Select(l => IniNodes.Fresh(l.Entry)));
		list.Body.Add(IniNodes.Fresh(packed.Call));

		return list;
	}

	private static string Prefix(IEnumerable<PackableBlock> group, List<ComponentSections> components)
	{
		var sections = group.Select(b => b.Block.Section).ToList();
		var owner = components.FirstOrDefault(c => sections.All(c.Ib.Contains));
		if (owner is not null)
			return Naming.ComponentStem(owner.Match);

		var names = sections.Select(s => s.Name).ToList();
		if (!names.All(n => n.StartsWith(OverridePrefix, StringComparison.OrdinalIgnoreCase)))
			return "";

		var suffixes = names.Select(n => n[OverridePrefix.Length..]).ToList();
		var prefix = suffixes.Aggregate(CommonStart);
		while (prefix.Length > 0 && suffixes.Any(n => n.Length > prefix.Length && char.IsLower(n[prefix.Length])))
			prefix = prefix[..^1];

		return prefix.Replace(" ", "");
	}

	private static string CommonStart(string first, string second) =>
		first[..first.Zip(second).TakeWhile(pair => pair.First == pair.Second).Count()];

	private sealed record PackableBlock(TextureBlock Block, IniEntry Call);
}
