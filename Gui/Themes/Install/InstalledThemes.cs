using System.Text.Json;
using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Gui.Themes.Format;
using ZZMI_Hub.Gui.Themes.Layers;

namespace ZZMI_Hub.Gui.Themes.Install;

public static partial class InstalledThemes
{
	[GeneratedRegex("^[a-z0-9][a-z0-9_-]{0,63}$")]
	private static partial Regex IdRegex();

	public static bool IsValidId(string id) => IdRegex().IsMatch(id) && id != ThemeManifest.PlainId;

	public static (List<Theme> Themes, List<Message> Problems) List(string folder)
	{
		var problems = new List<Message>();
		var manifests = new Dictionary<string, InstalledPack>(StringComparer.Ordinal);
		foreach (var directory in PackFolders.List(folder, problems))
		{
			if (PackFolders.IsLeftover(Path.GetFileName(directory)))
				continue;

			var (manifest, problem) = Load(directory);
			if (manifest is not null)
				manifests[manifest.Id] = new InstalledPack(manifest, Path.GetFullPath(directory));
			else
				problems.Add(Message.Of(MessageCode.NotValid, Path.GetFileName(directory)).Because(problem!));
		}

		var themes = manifests.Values.Select(m => m.Manifest.Resolve(m.Folder, manifests)).ToList();
		return (themes, problems);
	}

	public static Theme Compose(Theme theme, IEnumerable<Theme> installed, ThemeChoice choice) =>
		ThemeResolver.Compose(theme, installed, choice);

	public static (ThemeManifest? Manifest, Message? Problem) Load(string directory) => Load(directory, Path.GetFileName(directory));

	internal static (ThemeManifest? Manifest, Message? Problem) Load(string directory, string id)
	{
		var path = Path.Combine(directory, ThemeManifest.FileName);
		if (!File.Exists(path))
			return (null, Message.Of(MessageCode.PathMissing, ThemeManifest.FileName));

		try
		{
			if (PackLinks.Find(directory) is { } link)
				return (null, Message.Of(MessageCode.PackHasLink, link));

			var manifest = ParseManifest(File.ReadAllText(path));
			if (!IsValidId(manifest.Id) && manifest.Id != ThemeManifest.PlainId)
				return (null, Message.Of(MessageCode.ThemeIdInvalid, manifest.Id));

			return manifest.Id.Equals(id, StringComparison.Ordinal)
				? (manifest, null)
				: (null, Message.Of(MessageCode.IdMismatch, id, manifest.Id));
		}
		catch (Exception exception) when (ThemeProblems.IsReadFailure(exception))
		{
			return (null, ThemeProblems.Unread(ThemeManifest.FileName, exception));
		}
	}

	public static ThemeManifest ParseManifest(string json)
	{
		var manifest = JsonSerializer.Deserialize(json, ThemeJson.Default.ThemeManifest) ?? throw new JsonException("The file is empty.");
		if (MemberHoldingNull(manifest) is { } member)
			throw new JsonException($"A value in \"{member}\" is null.");

		return manifest;
	}

	private static string? MemberHoldingNull(ThemeManifest manifest)
	{
		(string Member, IEnumerable<object?> Values)[] members =
		[
			("fonts", manifest.Fonts),
			("atlases", manifest.Atlases.Values),
			("modules", manifest.Modules.Values),
			("options", manifest.Options),
			("options", manifest.Options.OfType<ThemeOption>().SelectMany(option => option.Modules.Values)),
		];

		return members.FirstOrDefault(m => m.Values.Contains(null)).Member;
	}
}
