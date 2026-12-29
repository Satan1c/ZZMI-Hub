using ZZMI_Hub.Core.Buffers.Formats;

namespace ZZMI_Hub.Core.Buffers.Layouts;

public sealed record ElementOverride(string Key, ElementFormat? Format = null, int? Offset = null);
