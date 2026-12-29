using System.Text.Json;

namespace ZZMI_Hub.Core.Lsp.Highlighting;

internal static class XxmiGrammar
{
	private const string Language = "migoto";
	private const string Scope = "source.migoto";

	public static bool IsContributed(string packageJson)
	{
		try
		{
			using var document = JsonDocument.Parse(File.ReadAllText(packageJson));

			return document.RootElement.TryGetProperty("contributes", out var contributes)
				&& contributes.TryGetProperty("grammars", out var grammars)
				&& grammars.ValueKind == JsonValueKind.Array
				&& grammars.EnumerateArray().Any(IsXxmi);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
		{
			return false;
		}
	}

	private static bool IsXxmi(JsonElement grammar) =>
		Text(grammar, "language") == Language && Text(grammar, "scopeName") == Scope;

	private static string? Text(JsonElement element, string name) =>
		element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
			? value.GetString()
			: null;
}
