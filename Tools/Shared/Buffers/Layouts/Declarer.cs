using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public static class Declarer
{
	public static bool Declare(this ModContext mod, string step, ResourceInfo resource, VertexLayout buffer, VertexLayout game,
		IReadOnlyList<ResourceBinding> bindings, IReadOnlyList<LayoutDeclaration> stale)
	{
		var sources = game.Elements.Select(e => (Game: e, Source: buffer.Find(e.Key) ?? Alias(e, buffer))).ToList();
		var missing = sources.Where(s => s.Source is null).Select(s => s.Game.Key).ToList();
		if (missing.Count > 0)
		{
			mod.Report.Warning(step, ReportSubject.Of(resource.Section), MessageCode.NothingToReadFrom, string.Join(", ", missing));
			return false;
		}

		var slots = bindings.Where(b => b.Slot.StartsWith("vb", StringComparison.OrdinalIgnoreCase)).DistinctBy(b => b.Entry.Entry).ToList();
		if (slots.Count == 0)
		{
			mod.Report.Warning(step, ReportSubject.Of(resource.Section), MessageCode.NeverBound);
			return false;
		}

		var pairs = sources.Select(s => (s.Game, Source: s.Source!)).ToList();
		var wanted = slots.Select(binding => (Binding: binding, Lines: Lines(binding.Slot.ToLowerInvariant(), pairs).ToList())).ToList();
		if (!AlreadyDeclared(wanted, stale))
		{
			DeclaredLayouts.Remove(mod, step, stale, MessageCode.DeclarationReplaced);
			foreach (var (binding, lines) in wanted)
				Insert(mod, step, binding, lines);
		}

		SetStride(mod, step, resource, buffer.Stride);
		return true;
	}

	private static VertexElement? Alias(VertexElement element, VertexLayout buffer) => element.Semantic.ToUpperInvariant() switch
	{
		"TEXCOORD" => buffer.Find("TEXCOORD0"),
		"COLOR" => buffer.Find("COLOR0"),
		_ => null,
	};

	private static IEnumerable<IniEntry> Lines(string slot, IEnumerable<(VertexElement Game, VertexElement Source)> pairs)
	{
		foreach (var (game, source) in pairs)
		{
			if (game.Format != source.Format)
				yield return new IniEntry(LayoutDeclaration.KeyFor(slot, "Format", game), source.Format.Name);

			yield return new IniEntry(LayoutDeclaration.KeyFor(slot, "Offset", game), source.Offset.ToString());
		}
	}

	private static bool AlreadyDeclared(List<(ResourceBinding Binding, List<IniEntry> Lines)> wanted, IReadOnlyList<LayoutDeclaration> stale) =>
		stale.Count == wanted.Sum(w => w.Lines.Count) && wanted.All(w => FollowsBinding(w.Binding, w.Lines));

	private static bool FollowsBinding(ResourceBinding binding, List<IniEntry> lines)
	{
		var container = binding.Entry.Container;
		var after = container.Skip(container.IndexOf(binding.Entry.Entry) + 1).Take(lines.Count).OfType<IniEntry>().ToList();

		return after.Select(Spelled).SequenceEqual(lines.Select(Spelled));
	}

	private static (string Key, string Value) Spelled(IniEntry entry) => (entry.Key, entry.ValueCode.Trim());

	private static void Insert(ModContext mod, string step, ResourceBinding binding, List<IniEntry> lines)
	{
		var container = binding.Entry.Container;
		container.InsertRange(container.IndexOf(binding.Entry.Entry) + 1, lines);
		mod.IniEdited(step, ReportSubject.Of(binding.Entry.Section, binding.Entry.Entry), MessageCode.LayoutDeclared, binding.ResourceName, binding.Slot);
	}

	private static void SetStride(ModContext mod, string step, ResourceInfo resource, int stride)
	{
		if (resource.Stride == stride)
			return;

		resource.Section.Set("stride", stride.ToString());
		mod.IniEdited(step, ReportSubject.Of(resource.Section), MessageCode.StrideChanged, resource.Stride, stride);
	}
}
