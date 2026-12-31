using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Gui.ViewModels.Tools;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Main;

public sealed partial class MainViewModel
{
	public Task ResourcesRefresh { get; private set; } = Task.CompletedTask;

	private const int PathSettleMilliseconds = 300;

	public TimeSpan PathSettleDelay { get; init; } = TimeSpan.FromMilliseconds(PathSettleMilliseconds);

	internal Task ScanGate { get; init; } = Task.CompletedTask;

	private int _pathVersion;
	private int _operations;

	partial void OnPathChanged(string value) => Rescan(value);

	partial void OnIncludeDisabledChanged(bool value) => Rescan(Path);

	private void Rescan(string path)
	{
		Mods.Set([]);
		ResourcesRefresh = RefreshResources(path, ++_pathVersion, _operations, Status, ResourcesRefresh);
	}

	private async Task RefreshResources(string path, int version, int operations, string status, Task previous)
	{
		await Task.Delay(PathSettleDelay);
		await previous;
		if (version != _pathVersion)
			return;

		await ScanGate;
		var (mods, buffers, notes, problems) = await Task.Run(() => Scan(path));
		Mods.Set(mods);
		Selection.SetResources(buffers);

		if (version != _pathVersion || operations != _operations)
			return;

		if (problems.Count > 0)
			Status = Sentences(problems);
		else if (Status == status)
			Status = Sentences(notes);
	}

	private static string Sentences(IEnumerable<Message> messages) => string.Join(' ', messages.Select(message => message.Sentence()));

	private (List<string> Mods, List<ResourceChoice> Buffers, List<Message> Notes, List<Message> Problems) Scan(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
			return ([], [], [Message.Of(MessageCode.ChoosePath)], []);

		try
		{
			var mods = HubApi.Mods(new ApiModsRequest { Path = path, IncludeDisabled = IncludeDisabled }).Mods;
			var (buffers, notes, problems) = VertexBuffers(path);
			return ([.. mods], buffers, notes, problems);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return ([], [], [], [Message.Of(MessageCode.CouldNotRead, path).Because(Message.From(exception))]);
		}
	}

	private (List<ResourceChoice> Buffers, List<Message> Notes, List<Message> Problems) VertexBuffers(string path)
	{
		var request = new ApiAnalyzeRequest { Path = path, Identify = false, Lint = false, IncludeDisabled = IncludeDisabled };
		var analysis = HubApi.Analyze(request);
		var buffers = analysis.Mods
			.SelectMany(mod => BufferKinds.Buffers(mod, path))
			.OrderBy(r => r.Mod, StringComparer.OrdinalIgnoreCase)
			.ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
		var notes = (analysis.Error is { } error ? [error] : analysis.Notes).Select(note => note.ToMessage()).ToList();
		var problems = analysis.Mods
			.SelectMany(mod => mod.Diagnostics)
			.Where(diagnostic => diagnostic.Message.Code == (int)MessageCode.ModSkippedUnreadable)
			.Select(diagnostic => diagnostic.Message.ToMessage())
			.Distinct()
			.ToList();

		return (buffers, notes, problems);
	}
}
