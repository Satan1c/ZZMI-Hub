namespace ZZMI_Hub.Gui.ViewModels.Analysis.Code;

public sealed record CodeSpan(string Text, Role Role, Func<string>? Tip = null);
