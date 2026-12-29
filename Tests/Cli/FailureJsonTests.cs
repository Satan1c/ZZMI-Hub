using System.Text.Json;
using System.Text.Json.Nodes;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Tests.Cli;

[Trait("Area", "Cli")]
public sealed class FailureJsonTests
{
	[Theory]
	[InlineData("bad data", "bad data")]
	[InlineData("Could not load '/Users/Anna Maria/My Mods/hair.buf'.", "Could not load '[path]'.")]
	[InlineData("Could not load '/Users/Anna Maria'.", "Could not load '[path]'.")]
	[InlineData("/home/anna/mods/hair.buf has 3 bytes", "[path] has 3 bytes")]
	[InlineData(@"C:\Users\O'Brien\Mods\hair.buf has 3 bytes", "[path] has 3 bytes")]
	[InlineData(@"no access to ""\\server\share\mods""", @"no access to ""[path]""")]
	[InlineData("see file:///home/anna/mod.ini", "see file:[path]")]
	[InlineData("first /home/anna/a.ini\nthen D:/Mods/b.ini", "first [path]\nthen [path]")]
	[InlineData("3/4 of the and/or lines", "3/4 of the and/or lines")]
	public void An_unexpected_failure_names_its_type_and_text_without_folders(string text, string shown) =>
		Assert.Equal($"System.FormatException: {shown}", (string?)Json(new FormatException(text))["args"]!.AsArray().Single());

	[Fact]
	public void The_stack_trace_stays_out_of_the_json()
	{
		var failure = Json(Thrown());

		Assert.Equal(["code", "args"], failure.Select(property => property.Key));
		Assert.DoesNotContain(nameof(Thrown), failure.ToJsonString());
	}

	private static JsonObject Json(Exception exception) =>
		JsonNode.Parse(JsonSerializer.Serialize(ApiMessage.From(Message.Describing(exception)), ApiJson.Default.ApiMessage))!.AsObject();

	private static Exception Thrown()
	{
		try
		{
			throw new FormatException("bad data");
		}
		catch (FormatException exception)
		{
			return exception;
		}
	}
}
