using System.Globalization;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Gui.ViewModels.Wording;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Summaries;

public static class SummaryRows
{
	public static (IReadOnlyList<SummaryRow> Rows, IReadOnlyList<Message> Others) Split(
		IEnumerable<Message> messages, bool compact = false)
	{
		List<SummaryRow> rows = [];
		List<Message> others = [];

		foreach (var message in messages)
		{
			var own = Of(message, compact);
			if (own is null)
				others.Add(message);
			else
				rows.AddRange(own);
		}

		return (rows, others);
	}

	public static (IReadOnlyList<SummaryRow> Rows, IReadOnlyList<Message> Others) Split(
		IEnumerable<ApiMessage> messages, bool compact = false) =>
		Split(messages.Select(m => m.ToMessage()), compact);

	public static IReadOnlyList<SummaryRow>? Of(Message message, bool compact = false) => message switch
	{
		{ Code: MessageCode.FixerDataUsed, Args: [var path, var characters, var source, var built] } =>
			compact ? [new("Characters", characters)] : FixerData(path, characters, source, built),
		{ Code: MessageCode.IniFilesFound, Args: [var count, var folder] } =>
			compact ? [Mods(count)] : [Mods(count), new("Folder", folder, true)],
			{ Code: MessageCode.IniFilesChosen, Args: [var chosen, var total, var folder] } =>
				compact ? [new("Mods", $"{chosen} of {total}")] : [new("Mods", $"{chosen} of {total}"), new("Folder", folder, true)],
		_ => null,
	};

	private static SummaryRow Mods(string count) =>
		new("Mods", Words.IniFiles(long.Parse(count, CultureInfo.InvariantCulture)));

	private static IReadOnlyList<SummaryRow> FixerData(string path, string characters, string source, string built) =>
	[
		new("Fixer data", path, true),
		new("Characters", characters),
		.. FixerSources.Split(source).Select(s =>
			new SummaryRow(s.Label, s.Commit is null ? s.Repository : $"{s.Repository} @ {s.Commit}", true)),
		new("Source date", built),
	];
}
