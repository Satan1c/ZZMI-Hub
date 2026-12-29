using System.Text.Json;
using ZZMI_Hub.Core.Lsp.Runtime;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Lsp.Editors;

internal sealed class ManifestEditorSetup(XxmiHost host, HttpClient client, string id, string name, string binary, Func<string, bool>? isLeftOut = null) : IEditorSetup
{
	private const string Flatpak = "linux-flatpak";

	public string Id => id;

	public string Name => name;

	public bool IsDetected() => Locate(NewestCachedManifest()).Source != EditorSource.None;

	public Task<EditorStatus> Status(string? expectedClient, CancellationToken cancel = default)
	{
		var manifest = NewestCachedManifest();
		var location = Locate(manifest);

		return Task.FromResult(location.Source == EditorSource.None
			? EditorStatus.NotFound(id, name, EditorFolders.Get(host, id))
			: new EditorStatus(id, name, location.Source, location.Cli, ConfigState(manifest), PieceState.NotApplicable, EditorFolders.Get(host, id)));
	}

	public Task<EditorFolderResult> SetFolder(string folder, CancellationToken cancel = default)
	{
		var manifest = NewestCachedManifest();
		var writable = manifest is null ? [] : Targets(manifest).Select(target => target.Folder).Distinct();

		return EditorFolders.Set(host, id, Path.GetFullPath(folder), CliPaths(), writable, cancel);
	}

	public EditorFolderResult ClearFolder() => EditorFolders.Clear(host, id);

	public async Task<EditorSetupResult> Apply(XxmiInstall install, CancellationToken cancel = default)
	{
		try
		{
			var manifest = EditorManifest.Load(Path.Combine(install.EditorsFolder, "manifest.json"));
			var writer = new ManifestEntryWriter(client, install.CacheFolder, host.Platform.IsWindows ? null : install.ServerPath);
			var changed = new List<string>();

			foreach (var (file, folder) in Targets(manifest).Where(target => isLeftOut?.Invoke(Path.Combine(target.Folder, target.File.Target)) != true))
				changed.Add(await writer.Write(file, folder, cancel));

			return new EditorSetupResult(true, changed, []);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException
			or HttpRequestException or MessageException or JsonException)
		{
			return EditorSetupResult.Failed(Message.Of(MessageCode.LspEditorSetupFailed, name).Because(Message.From(exception)));
		}
	}

	private IEnumerable<(ManifestFile File, string Folder)> Targets(EditorManifest manifest) =>
		from system in Systems(manifest).DefaultIfEmpty(host.Platform.Os)
		from file in manifest.FilesOf(id)
		where manifest.Root(file.Root, system) is not null
		select (file, RootPath.Expand(manifest.Root(file.Root, system)!, host));

	private string[] CliPaths() => [Path.Combine("bin", binary + (host.Platform.IsWindows ? ".exe" : ""))];

	private EditorLocation? Custom() => EditorFolders.Custom(host, id, CliPaths());

	private EditorLocation Locate(EditorManifest? manifest) =>
		Custom() ?? (host.FindExecutable(binary) is { } cli ? EditorLocation.OnPath(cli)
			: manifest is not null && Systems(manifest).Any() ? new EditorLocation(null, EditorSource.Configuration)
			: EditorLocation.None);

	private PieceState ConfigState(EditorManifest? manifest)
	{
		var targets = manifest is null ? [] : Targets(manifest).ToList();

		return targets.Count > 0 && targets.All(target => File.Exists(Path.Combine(target.Folder, target.File.Target)))
			? PieceState.Present(null)
			: PieceState.Missing;
	}

	private IEnumerable<string> Systems(EditorManifest manifest)
	{
		if (Custom() is not null || host.FindExecutable(binary) is not null || HasRoot(manifest, host.Platform.Os))
			yield return host.Platform.Os;

		if (host.Platform.Os == Platform.Linux && HasRoot(manifest, Flatpak))
			yield return Flatpak;
	}

	private bool HasRoot(EditorManifest manifest, string system) => manifest.FilesOf(id).Any(file =>
		manifest.Root(file.Root, system) is { } template && Directory.Exists(RootPath.Expand(template, host)));

	private EditorManifest? NewestCachedManifest()
	{
		if (!Directory.Exists(host.CacheFolder))
			return null;

		var newest = new DirectoryInfo(host.CacheFolder).EnumerateDirectories()
			.Select(folder => Path.Combine(folder.FullName, "editors", "manifest.json"))
			.Where(File.Exists)
			.OrderByDescending(File.GetLastWriteTimeUtc)
			.FirstOrDefault();

		try
		{
			return newest is null ? null : EditorManifest.Load(newest);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MessageException or JsonException or KeyNotFoundException)
		{
			// Ignored: this manifest only helps to find the editor, and Apply reports the errors of the installed one.
			return null;
		}
	}
}
