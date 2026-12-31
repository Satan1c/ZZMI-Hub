using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Text;

namespace ZZMI_Hub.Tests.Project;

[Trait("Area", "Project")]
public sealed partial class MessageTextTests
{
	public static TheoryData<string> Languages =>
		[.. Directory.EnumerateFiles(SourceTree.PathOf("Text"), LanguageReader.MessagesFile, SearchOption.AllDirectories)
			.Where(file => !SourceTree.FolderOf(file).Contains("/bin/") && !SourceTree.FolderOf(file).Contains("/obj/"))
			.Select(SourceTree.FolderOf)];

	[Theory]
	[MemberData(nameof(Languages))]
	public void Every_message_has_a_text_in_every_language(string language)
	{
		var (texts, problems) = LanguageReader.Read(LanguageReader.MessagesFile, File.ReadAllText(SourceTree.PathOf($"{language}/{LanguageReader.MessagesFile}")));

		Assert.Empty(problems);
		Assert.Empty(Enum.GetValues<MessageCode>().Except(texts.Keys));
	}

	[Fact]
	public void No_english_text_has_a_plural_in_brackets()
	{
		var lazy = Enum.GetValues<MessageCode>().Where(code => LazyPluralRegex().IsMatch(Language.English.Template(code)));

		Assert.Empty(lazy);
	}

	[Fact]
	public void A_released_message_keeps_its_number()
	{
		var released = File.ReadLines(SourceTree.PathOf("Tests/Project/ReleasedCodes.csv"))
			.Select(line => line.Split(','))
			.ToDictionary(fields => fields[1], fields => int.Parse(fields[0]));

		var current = Enum.GetValues<MessageCode>().ToDictionary(code => code.ToString(), code => (int)code);
		var moved = released.Where(code => current.TryGetValue(code.Key, out var number) && number != code.Value).Select(code => code.Key);
		var reused = current.Where(code => released.ContainsValue(code.Value) && !released.ContainsKey(code.Key)).Select(code => code.Key);

		Assert.Empty(moved);
		Assert.Empty(reused);
	}

	[GeneratedRegex(@"\((s|es)\)")]
	private static partial Regex LazyPluralRegex();
}
