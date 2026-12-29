using ZZMI_Hub.Core.Packs;

namespace ZZMI_Hub.Gui.ViewModels.Updates;

public readonly record struct UpdatablePack(
	string Name, Func<CancellationToken, PackUpdate> Check, Func<CancellationToken, PackUpdate> Apply);
