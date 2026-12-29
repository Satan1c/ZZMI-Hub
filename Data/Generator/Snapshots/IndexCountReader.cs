using ZZMI_Hub.Core.Buffers;
using ZZMI_Hub.Core.Buffers.Dumps;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal sealed class IndexCountReader(GitRepository git, IProgress<string>? progress = null)
{
	private const int HeaderBytes = 512;

	private readonly Dictionary<string, (int First, int Count)?> _declared = [];
	private readonly WarningLog _warnings = new(progress);

	public void Fill(ComponentSnapshot component, string commit, List<string> files, string stem)
	{
		ReadDumps(component, commit, files);
		ReadDrawRanges(component, commit, files, stem);

		var last = component.Parts.MaxBy(p => p.FirstIndex);
		var total = last?.IndexCount is null ? TotalIndices(component, commit, files) : null;
		IndexCountFill.Fill(component, total, _warnings.Add);
	}

	private void ReadDumps(ComponentSnapshot component, string commit, List<string> files)
	{
		if (component.Parts.All(p => p.IndexCount is not null))
			return;

		var dumps = DumpFiles.IndexDumps(files, component.Ib);
		foreach (var part in component.Parts.Where(p => p.IndexCount is null))
		{
			if (!dumps.TryGetValue(part.Class, out var dump))
				continue;

			if (Declared(commit, dump) is var (first, count) && first == part.FirstIndex)
				part.IndexCount = count;
		}
	}

	private void ReadDrawRanges(ComponentSnapshot component, string commit, List<string> files, string stem)
	{
		if (component.Parts.All(p => p.IndexCount is not null) || DumpFiles.UnhashedDump(files, stem) is not { } dump)
			return;

		var draws = DumpHeader.Parse(git.Show(commit, dump.HeaderPath)!).Draws;
		foreach (var part in component.Parts.Where(p => p.IndexCount is null))
		{
			var draw = draws.FirstOrDefault(d => d.FirstIndex == part.FirstIndex);
			if (IsWholeTriangles(draw.IndexCount))
				part.IndexCount = draw.IndexCount;
		}
	}

	private int? TotalIndices(ComponentSnapshot component, string commit, List<string> files)
	{
		if (DumpFiles.IndexBuffer(files, component.Ib) is not { } buffer || !files.Contains(Path.ChangeExtension(buffer, ".fmt")))
			return null;

		var header = DumpHeader.Parse(git.Show(commit, Path.ChangeExtension(buffer, ".fmt"))!);
		var size = IndexBuffer.IndexSize(header.Fields.GetValueOrDefault("format"));

		return git.ShowBytes(commit, buffer)!.Length / size;
	}

	private (int First, int Count)? Declared(string commit, string file)
	{
		var blob = git.BlobId(commit, file)!;
		if (!_declared.TryGetValue(blob, out var declared))
			_declared[blob] = declared = Parse(git.ShowStart(commit, file, HeaderBytes)!.Value);

		return declared;
	}

	private static (int, int)? Parse((string Text, bool Whole) start)
	{
		var header = DumpHeader.Parse(CompleteLines(start));
		if (header.Int("first index") is { } first && header.Int("index count") is { } count && IsWholeTriangles(count))
			return (first, count);

		return null;
	}

	private static bool IsWholeTriangles(int count) => count > 0 && count % 3 == 0;

	private static string CompleteLines((string Text, bool Whole) start)
	{
		if (start.Whole || start.Text.EndsWith('\n'))
			return start.Text;

		return start.Text[..(start.Text.LastIndexOf('\n') + 1)];
	}
}
