using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Tests.Game;

namespace ZZMI_Hub.Tests.Safety.Steps;

internal sealed class StepRun(OutdatedMods mods)
{
	private Func<IReadOnlyList<ModContext>, IEnumerable<ModContext>> _steps = all => all;

	public StepRun Then(string folder, Action<ModContext> action) => ThenAll(mod =>
	{
		if (mod.Name.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
			action(mod);
	});

	public StepRun ThenAll(Action<ModContext> action)
	{
		var earlier = _steps;
		_steps = all => earlier(all).Then(new ActionStep(action));

		return this;
	}

	public StepRun ThenWhenAllAreDone()
	{
		var earlier = _steps;
		_steps = all => earlier(all).ToList();

		return this;
	}

	public PipelineResult Commit() => Commit(options: null);

	public PipelineResult Commit(CommitOptions? options) => new ModRun(ModWorkspace.Open(mods.Folder).Mods, _steps).Commit(options);
}
