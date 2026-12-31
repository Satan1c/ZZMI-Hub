using ZZMI_Hub.Core.Buffers.Dumps;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;
using ZZMI_Hub.Data.Generator.Snapshots;

namespace ZZMI_Hub.Data.Generator.Geometry;

internal sealed class VertexParts(GitRepository git, string commit, DumpFile dump, IDumpReader reader, WarningLog warnings)
{
	public string?[] Of(ComponentSnapshot component, List<string> files, int vertexCount)
	{
		var type = Path.GetExtension(dump.Path);
		var readable = files.Where(f => f.EndsWith(type, StringComparison.OrdinalIgnoreCase)).ToList();
		var partOf = new string?[vertexCount];

		if (DumpFiles.IndexBuffer(readable, component.Ib) is { } buffer)
			MarkFromBuffer(partOf, component, buffer);
		else if (dump.IsUnhashed)
			MarkFromPartFiles(partOf, component, readable);
		else
			MarkFromPartDumps(partOf, component, readable);

		return partOf;
	}

	private void MarkFromPartDumps(string?[] partOf, ComponentSnapshot component, List<string> files)
	{
		foreach (var (partClass, file) in DumpFiles.IndexDumps(files, component.Ib).OrderBy(kv => kv.Key, StringComparer.Ordinal))
			Mark(partOf, reader.ReadIndices(file), partClass);
	}

	private void MarkFromBuffer(string?[] partOf, ComponentSnapshot component, string buffer)
	{
		var indices = IndicesWithin(partOf.Length, buffer);
		foreach (var (part, range) in PartRanges(component.Parts, indices.Length))
			Mark(partOf, indices.AsSpan(range), part.Class);
	}

	private void MarkFromPartFiles(string?[] partOf, ComponentSnapshot component, List<string> files)
	{
		var draws = DumpHeader.Parse(git.Show(commit, dump.HeaderPath)!).Draws;
		foreach (var part in component.Parts.OrderBy(p => p.FirstIndex))
		{
			var file = dump.PartIndexPath(part.Class);
			if (!files.Contains(file))
			{
				warnings.Add($"{file}: missing; the vertices of {component.Name} part {part.Class} are not matched to a part");
				continue;
			}

			var indices = IndicesWithin(partOf.Length, file);
			Mark(partOf, indices.AsSpan(DrawOf(part, draws, file, indices.Length)), part.Class);
		}
	}

	private Range DrawOf(PartSnapshot part, IReadOnlyList<DrawRange> draws, string file, int total)
	{
		var draw = draws.FirstOrDefault(d => d.FirstIndex == part.FirstIndex);
		if (draw.IndexCount == 0)
			throw new InvalidDataException($"{dump.HeaderPath}: no draw starts at index {part.FirstIndex} of part {part.Class}");

		if (total == draws.Max(d => d.End))
			return draw.FirstIndex..(int)draw.End;

		if (total == draw.IndexCount)
			return ..;

		throw new InvalidDataException($"{file}: {Plural.Count(total, "index fits", "indices fit")} neither the whole buffer nor the draw of {draw.IndexCount} from {draw.FirstIndex}");
	}

	private uint[] IndicesWithin(int vertexCount, string file)
	{
		var indices = reader.ReadIndices(file);
		if (indices.Length > 0 && indices.Max() is var highest && highest >= vertexCount)
			throw new InvalidDataException($"{file}: index {highest} is past the {Plural.Count(vertexCount, "vertex", "vertices")}");

		return indices;
	}

	private static void Mark(string?[] partOf, ReadOnlySpan<uint> indices, string partClass)
	{
		foreach (var index in indices)
		{
			if (index < partOf.Length)
				partOf[index] ??= partClass;
		}
	}

	private static IEnumerable<(PartSnapshot Part, Range Range)> PartRanges(List<PartSnapshot> parts, int total)
	{
		var ordered = parts.OrderBy(p => p.FirstIndex).ToList();
		for (var i = 0; i < ordered.Count; i++)
		{
			var start = Math.Min(ordered[i].FirstIndex, total);
			var end = ordered[i].IndexCount is { } count ? start + count : i + 1 < ordered.Count ? ordered[i + 1].FirstIndex : total;
			yield return (ordered[i], start..Math.Clamp(end, start, total));
		}
	}
}
