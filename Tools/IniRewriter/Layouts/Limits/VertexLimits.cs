using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter.Layouts.Limits;

internal static class VertexLimits
{
	private const string Count = "override_vertex_count";
	private const string Stride = "override_byte_stride";

	public static void Fill(LayoutRun run, ComponentSections component, IEnumerable<IniSection> sections, MeshSize size)
	{
		foreach (var section in sections)
		{
			if (size.StrideDisagrees)
			{
				run.Warning(section, MessageCode.VertexStrideDisagrees);
				continue;
			}

			// XXMI rejects a vertex count without a stride and ignores a stride without a count.
			if (!IsComplete(size) && !IsSet(section, Count) && !IsSet(section, Stride))
			{
				run.Warning(section, MessageCode.VertexCountUnknown);
				continue;
			}

			var countSet = Set(run, component, section, Count, size.Vertices, "hash", size.Measured);
			Set(run, component, section, Stride, size.Stride, Count, overwrite: true);

			if (countSet && !size.Measured)
				run.Warning(section, MessageCode.VertexCountFromDraw);

			if (!IsSet(section, Count) || !IsSet(section, Stride))
				run.Warning(section, MessageCode.VertexCountUnknown);
		}
	}

	private static bool IsComplete(MeshSize size) => size.Vertices is not null && size.Stride is not null;

	private static bool IsSet(IniSection section, string key) =>
		section.Walk().Where(key).FirstOrDefault() is { } existing && !string.IsNullOrWhiteSpace(existing.Entry.Value);

	private static bool Set(LayoutRun run, ComponentSections component, IniSection section, string key, int? value, string after, bool overwrite)
	{
		if (value is not { } number)
			return false;

		var existing = section.Walk().Where(key).FirstOrDefault();
		if (existing is { Entry.Value: { } old } && !string.IsNullOrWhiteSpace(old))
			return overwrite && Correct(run, component, section, existing.Entry, number);

		if (existing is null)
			section.Set(key, number.ToString(), after);
		else
			existing.Entry.Value = number.ToString();

		run.Edited(component, section, MessageCode.Added, $"`{key} = {number}`");

		return true;
	}

	private static bool Correct(LayoutRun run, ComponentSections component, IniSection section, IniEntry entry, int number)
	{
		var old = entry.Value!.Trim();
		if (old == number.ToString())
			return false;

		entry.Value = number.ToString();
		run.Edited(component, section, MessageCode.ValueCorrected, $"`{entry.Key}`", old, number);

		return true;
	}
}
