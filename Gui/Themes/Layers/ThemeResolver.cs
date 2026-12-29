using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Install;

namespace ZZMI_Hub.Gui.Themes.Layers;

internal static class ThemeResolver
{
	public static Theme Resolve(
		this ThemeManifest manifest, string? folder, IReadOnlyDictionary<string, InstalledPack> installed,
		ThemeChoice? choice = null)
	{
		var chain = new List<(ThemeManifest Manifest, string? Folder)> { (manifest, folder) };
		var reason = manifest.IsOverlay ? ThemeProblems.UnsupportedFormat(manifest.Format) : Unsupported(chain, installed);
		if (reason is not null)
			return new Theme(manifest, folder, Theme.Defaults()) { Unsupported = reason };

		choice ??= ThemeChoice.None;
		var layers = new ThemeLayers();
		var parents = AddParents(layers, chain, choice);
		var options = layers.Add(manifest, folder, null, choice);

		if (!manifest.IsOverlay)
			AddOverlays(layers, installed, choice);

		return new Theme(manifest, folder, layers.Values)
		{
			Problems = layers.Problems,
			FontFiles = layers.Fonts,
			Atlases = layers.Atlases,
			Options = options,
			ParentOptions = parents,
		};
	}

	public static Theme Compose(Theme theme, IEnumerable<Theme> installed, ThemeChoice choice)
	{
		if (theme.IsOverlay)
		{
			var overlay = Message.Of(MessageCode.ThemeIsOverlay, theme.Id);
			return new Theme(theme.Manifest, theme.Folder, Theme.Defaults()) { Unsupported = overlay };
		}

		var known = installed.Where(t => t.Folder is not null)
			.ToDictionary(t => t.Id, t => new InstalledPack(t.Manifest, t.Folder!));
		return theme.Manifest.Resolve(theme.Folder, known, choice);
	}

	private static List<OptionGroup> AddParents(
		ThemeLayers layers, List<(ThemeManifest Manifest, string? Folder)> chain, ThemeChoice choice)
	{
		var groups = new List<OptionGroup>();
		foreach (var (parent, parentFolder) in Enumerable.Reverse(chain.Skip(1)))
		{
			var declared = layers.Add(parent, parentFolder, parent.Id, choice);
			if (declared.Count > 0)
				groups.Insert(0, new OptionGroup(parent.Id, parent.Name, declared));
		}

		return groups;
	}

	private static void AddOverlays(ThemeLayers layers, IReadOnlyDictionary<string, InstalledPack> installed, ThemeChoice choice)
	{
		foreach (var id in choice.Overlays.Distinct())
		{
			if (!installed.TryGetValue(id, out var overlay))
				continue;

			if (!overlay.Manifest.IsOverlay)
				layers.Problems.Add(Message.Of(MessageCode.ThemeNotOverlay, id));
			else if (ThemeProblems.UnsupportedFormat(overlay.Manifest.Format) is { } unsupported)
				layers.Problems.Add(Message.Of(MessageCode.NotValid, id).Because(unsupported));
			else
				layers.Add(overlay.Manifest, overlay.Folder, id, choice);
		}
	}

	private static Message? Unsupported(
		List<(ThemeManifest Manifest, string? Folder)> chain, IReadOnlyDictionary<string, InstalledPack> installed)
	{
		while (true)
		{
			var (manifest, _) = chain[^1];
			if (ThemeProblems.UnsupportedFormat(manifest.Format) is { } unsupported)
				return chain.Count == 1
					? unsupported
					: Message.Of(MessageCode.ThemeParentFormat, manifest.Id, manifest.Format);

			if (ThemeProblems.UnsupportedKind(manifest) is { } kind)
				return kind;
			if (manifest.Extends is null or ThemeManifest.PlainId)
				return null;
			if (!installed.TryGetValue(manifest.Extends, out var next))
				return Message.Of(MessageCode.ThemeParentMissing, manifest.Extends);
			if (chain.Any(c => c.Manifest.Id == next.Manifest.Id))
				return Message.Of(MessageCode.ThemeBuildsOnItself, chain.Count > 1 ? chain[1].Manifest.Id : manifest.Id);

			chain.Add((next.Manifest, next.Folder));
		}
	}
}
