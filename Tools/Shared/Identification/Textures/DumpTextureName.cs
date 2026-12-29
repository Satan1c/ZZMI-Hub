using System.Text.RegularExpressions;

namespace ZZMI_Hub.Tools.Shared.Identification.Textures;

public sealed partial record DumpTextureName(string MeshHash, string Slot)
{
	[GeneratedRegex(@"^(?<mesh>[0-9a-f]{8})_\d+_[0-9a-f]{8}_Hash_(?<slot>Diffuse|Normal|Light|Material)Map\.dds\z", RegexOptions.IgnoreCase)]
	private static partial Regex NameRegex();

	public static DumpTextureName? Parse(string? fileName)
	{
		if (fileName is null)
			return null;

		var match = NameRegex().Match(fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..]);
		if (!match.Success)
			return null;

		return new DumpTextureName(match.Groups["mesh"].Value, SlotOf(match.Groups["slot"].Value));
	}

	private static string SlotOf(string word) => word.ToLowerInvariant() switch
	{
		"diffuse" => MainSlots.Diffuse,
		"normal" => MainSlots.NormalMap,
		"light" => MainSlots.LightMap,
		_ => MainSlots.MaterialMap,
	};
}
