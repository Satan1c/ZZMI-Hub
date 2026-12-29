using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public static class ResourceConversion
{
	public static bool Convert(ModContext mod, string step, ResourceInfo resource, VertexLayout from, VertexLayout to, IReadOnlyList<LayoutDeclaration> declared, IVertexTransform? transform = null, BufferUser? user = null)
	{
		if (ConvertFile(mod, step, user, resource, from, to, transform) is not { } section)
			return false;

		var oldStride = resource.Stride;
		if (oldStride != to.Stride)
		{
			section.Set("stride", to.Stride.ToString());
			mod.IniEdited(step, ReportSubject.Of(section), MessageCode.StrideChanged, oldStride, to.Stride);
		}

		DeclaredLayouts.Remove(mod, step, declared);
		return true;
	}

	public static byte[]? ReadWhole(ModContext mod, ResourceInfo resource, VertexLayout layout)
	{
		if (resource.FullPath is not { } path || !mod.Files.Exists(path))
			return null;

		var data = mod.Files.ReadBeforeStep(path);
		return IsWhole(data, layout) ? data : null;
	}

	public static bool CheckReadable(ModContext mod, string step, ResourceInfo resource, VertexLayout layout)
	{
		return TryRead(mod, step, resource, layout) is not null;
	}

	private static string? ExistingPath(ModContext mod, string step, ResourceInfo resource)
	{
		if (resource.FullPath is { } path && mod.Files.Exists(path))
			return path;

		mod.Report.Warning(step, ReportSubject.Of(resource.Section), MessageCode.FileNotFound);
		return null;
	}

	private static byte[]? TryRead(ModContext mod, string step, ResourceInfo resource, VertexLayout layout)
	{
		if (ExistingPath(mod, step, resource) is not { } path)
			return null;

		var data = mod.Files.ReadBeforeStep(path);
		if (IsWhole(data, layout))
			return data;

		mod.Report.Warning(step, ReportSubject.Of(resource.Section), MessageCode.NotWholeVertices, data.Length, layout.Stride);
		return null;
	}

	private static bool IsWhole(byte[] data, VertexLayout layout) => layout.Stride != 0 && data.Length % layout.Stride == 0;

	private static IniSection? ConvertFile(ModContext mod, string step, BufferUser? user, ResourceInfo resource, VertexLayout from, VertexLayout to, IVertexTransform? transform)
	{
		if (TryRead(mod, step, resource, from) is not { } data)
			return null;

		var result = LayoutConverter.Convert(data, from, to, transform);
		if (SharedBufferWrite.Place(mod, step, user, resource, result.Data) is not { } placed)
			return null;

		if (placed.Outcome == WriteOutcome.Written && !result.Data.AsSpan().SequenceEqual(data))
			ReportConversion(mod, step, ReportSubject.Of(placed.Section), result);

		return placed.Section;
	}

	private static void ReportConversion(ModContext mod, string step, ReportSubject about, ConversionResult result)
	{
		mod.Report.Change(step, about, MessageCode.VerticesConverted, result.VertexCount);
		if (result.Filled.Count > 0)
			mod.Report.Change(step, about, MessageCode.Added, string.Join(", ", result.Filled));
		if (result.Dropped.Count > 0)
			mod.Report.Change(step, about, MessageCode.Dropped, string.Join(", ", result.Dropped));
	}
}
