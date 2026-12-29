using System.Text;
using ZZMI_Hub.Tests.Cases;

namespace ZZMI_Hub.Tests.Rules;

public sealed class CommentsTests
{
	[Theory]
	[MemberData(nameof(ModCases.Under), CaseRule.Comments, MemberType = typeof(ModCases))]
	public void Every_comment_of_the_author_is_still_there(string name)
	{
		var modCase = ModCase.Load(name);
		using var mod = modCase.Install();

		mod.Run();

		Assert.Empty(Lost(Comments(modCase.Input()), Comments(mod.Files())));
	}

	private static IEnumerable<string> Lost(IEnumerable<string> before, IEnumerable<string> after)
	{
		var left = after.CountBy(comment => comment).ToDictionary();

		return before.CountBy(comment => comment)
			.Where(comment => left.GetValueOrDefault(comment.Key) < comment.Value)
			.Select(comment => comment.Key);
	}

	private static IEnumerable<string> Comments(FileSet files) =>
		files.Where(file => file.Key.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
			.SelectMany(file => Encoding.Latin1.GetString(file.Value).Split('\n'))
			.Select(line => line.Trim())
			.Where(line => line.StartsWith(';'))
			.Select(line => line.TrimStart(';', ' ', '\t'));
}
