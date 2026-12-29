namespace ZZMI_Hub.Tests.Game.Evaluation;

internal static class GameFrame
{
	public static SortedDictionary<string, List<Draw>> Of(ModSections mod, IReadOnlyList<GameComponent> game, IReadOnlyDictionary<string, double> variables)
	{
		var runner = new CommandRunner(mod, variables);
		Play(runner, mod, game);

		return Play(runner, mod, game);
	}

	private static SortedDictionary<string, List<Draw>> Play(CommandRunner runner, ModSections mod, IReadOnlyList<GameComponent> game)
	{
		var frame = new SortedDictionary<string, List<Draw>>(StringComparer.Ordinal);

		foreach (var component in game)
		{
			frame[component.Name] = Skin(runner, mod, component);
			foreach (var part in component.Parts)
				frame[part.Name] = Render(runner, mod, component, part);
		}

		return frame;
	}

	private static List<Draw> Skin(CommandRunner runner, ModSections mod, GameComponent component)
	{
		runner.BeginSkinning(component);
		runner.RunOverrides(mod.Overrides(component.Hashes.Position));
		runner.RunOverrides(mod.Overrides(component.Hashes.Blend));

		return runner.End();
	}

	private static List<Draw> Render(CommandRunner runner, ModSections mod, GameComponent component, GamePart part)
	{
		runner.BeginPart(component, part);
		runner.RunOverrides(mod.Overrides(component.Hashes.Texcoord));
		runner.RunOverrides(mod.Overrides(component.Hashes.Blend));
		runner.CheckIndexBuffer();

		return runner.End();
	}
}
