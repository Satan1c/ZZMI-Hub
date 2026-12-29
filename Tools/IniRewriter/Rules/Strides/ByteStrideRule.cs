using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.Strides;

public sealed class ByteStrideRule(FixerIndex? index = null) : IIniRule
{
	private const string Key = "override_byte_stride";
	private static readonly string[] VertexSlots = ["vb0", "vb1", "vb2"];

	public void Apply(ModContext mod, string step, bool fix)
	{
		var overrides = mod.NamespaceAnalysis.Overrides;
		var strides = ResourceStrides.Of(mod.NamespaceCache);
		var own = AgreedStride(overrides, "vb0", strides);

		foreach (var info in overrides)
		{
			if (Written(info) is not { } written)
				continue;

			if ((own ?? GroupPositionStride.Of(mod, info, index)) is not { } position)
			{
				mod.Report.Warning(
					step, ReportSubject.Of(written.Setting.Section, written.Setting.Entry),
					MessageCode.ByteStrideUnchecked, written.Stride);
				continue;
			}

			if (written.Stride == position || BindsOwnStride(info, written.Stride))
				continue;

			if (fix && Replaces(info))
				Repair(mod, step, written.Setting, written.Stride, position);
			else
				Report(mod, step, written.Setting, written.Stride, position, SummedStride(overrides, position, strides));
		}
	}

	private static int? SummedStride(IReadOnlyList<OverrideInfo> overrides, int position, ResourceStrides strides) =>
		position + AgreedStrictStride(overrides, "vb1", strides) + AgreedStrictStride(overrides, "vb2", strides);

	private static bool Replaces(OverrideInfo info) =>
		info.InSlot("vb0").Any() || !VertexSlots.Any(slot => info.InSlot(slot).Any());

	private static bool BindsOwnStride(OverrideInfo info, int stride) =>
		!Replaces(info) && VertexSlots.SelectMany(info.InSlot).Any(b => b.Resource?.Stride == stride);

	private static (ScopedEntry Setting, int Stride)? Written(OverrideInfo info)
	{
		if (info.Section.Walk().Where(Key).FirstOrDefault() is not { } setting)
			return null;

		return int.TryParse(setting.Entry.ValueCode, out var stride) ? (setting, stride) : null;
	}

	private static void Report(ModContext mod, string step, ScopedEntry setting, int stride, int position, int? sum) =>
		mod.Report.Warning(
			step, ReportSubject.Of(setting.Section, setting.Entry),
			stride == sum ? MessageCode.ByteStrideLooksSummed : MessageCode.ByteStrideMismatch, stride, position);

	private static void Repair(ModContext mod, string step, ScopedEntry setting, int stride, int position)
	{
		setting.Entry.Value = position.ToString();
		mod.IniEdited(step, ReportSubject.Of(setting.Section, setting.Entry), MessageCode.StrideChanged, stride, position);
	}

	internal static int? AgreedStride(IEnumerable<OverrideInfo> overrides, string slot, ResourceStrides strides) =>
		DistinctSingle(BoundStrides(overrides, slot, strides).Where(s => s is not null));

	private static int? AgreedStrictStride(IEnumerable<OverrideInfo> overrides, string slot, ResourceStrides strides) =>
		DistinctSingle(BoundStrides(overrides, slot, strides));

	private static IEnumerable<int?> BoundStrides(
		IEnumerable<OverrideInfo> overrides,
		string slot,
		ResourceStrides strides) =>
		overrides.SelectMany(o => o.InSlot(slot)).Select(b => strides.Of(b.Resource));

	private static int? DistinctSingle(IEnumerable<int?> strides) =>
		strides.Distinct().ToList() is [{ } stride] ? stride : null;
}
