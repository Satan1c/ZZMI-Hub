using ZZMI_Hub.Gui.ViewModels.Analysis.Code;
using ZZMI_Hub.Gui.ViewModels.Analysis.Variables;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Analysis;

public sealed class OverrideViewModel(
	ApiOverride item, ILookup<int, ApiDiagnostic> diagnostics, IReadOnlyDictionary<string, string> missing,
	IReadOnlyDictionary<string, VariableViewModel> variables)
{
	public IReadOnlyList<CodeLine> Lines { get; } = OverrideCode.Lines(item, diagnostics, missing, variables);

	public IReadOnlyList<Block> Blocks => field ??= Block.Of(Lines);
}
