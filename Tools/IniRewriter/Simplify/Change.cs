namespace ZZMI_Hub.Tools.IniRewriter.Simplify;

internal sealed record Change(int Line, string Text, bool IsCondition = false);
