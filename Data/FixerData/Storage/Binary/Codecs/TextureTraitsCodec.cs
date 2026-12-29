using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal static class TextureTraitsCodec
{
	private const int HasFormat = 1;
	private const int HasDhash = 1 << 1;

	public static void Write(WriteStreams streams, StringTable componentNames, List<CharacterHistory> characters)
	{
		var formats = StringTable.Sorted(AllTraits(characters).Select(traits => traits.Format).OfType<string>());
		formats.Write(streams[FixerStream.TraitFormat]);

		foreach (var character in characters)
		{
			streams[FixerStream.TraitComponentCount].Number(character.Textures.Count);

			foreach (var (component, textures) in character.Textures.OrderBy(entry => entry.Key, StringComparer.Ordinal))
			{
				streams[FixerStream.TraitComponent].Number(componentNames.Index(component));
				WriteTextures(streams, textures, formats);
			}
		}
	}

	public static void Read(ReadStreams streams, StringTable componentNames, List<CharacterHistory> characters, DecodeBudget budget)
	{
		var formats = StringTable.Read(streams[FixerStream.TraitFormat]);

		foreach (var character in characters)
		{
			for (var count = streams[FixerStream.TraitComponentCount].Count(); count > 0; count--)
			{
				var component = componentNames[streams[FixerStream.TraitComponent].Count()];
				if (!character.Textures.TryAdd(component, ReadTextures(streams, formats, budget)))
					throw ByteCursor.Corrupt("A character in the fixer data lists the textures of a component twice.");
			}
		}
	}

	private static IEnumerable<TextureTraits> AllTraits(List<CharacterHistory> characters) =>
		characters.SelectMany(character => character.Textures.Values).SelectMany(textures => textures.Values);

	private static void WriteTextures(WriteStreams streams, Dictionary<string, TextureTraits> textures, StringTable formats)
	{
		streams[FixerStream.TraitCount].Number(textures.Count);

		foreach (var (hash, traits) in textures.OrderBy(entry => entry.Key, StringComparer.Ordinal))
		{
			streams[FixerStream.TraitHash].Hash(hash);
			WriteTraits(streams, traits, formats);
		}
	}

	private static Dictionary<string, TextureTraits> ReadTextures(ReadStreams streams, StringTable formats, DecodeBudget budget)
	{
		var count = streams[FixerStream.TraitCount].Count();
		budget.Spend(count);

		var textures = new Dictionary<string, TextureTraits>();
		for (; count > 0; count--)
		{
			if (!textures.TryAdd(streams[FixerStream.TraitHash].Hash(), ReadTraits(streams, formats)))
				throw ByteCursor.Corrupt("A component in the fixer data lists a texture twice.");
		}

		return textures;
	}

	private static void WriteTraits(WriteStreams streams, TextureTraits traits, StringTable formats)
	{
		streams[FixerStream.TraitFlags].Byte((byte)((traits.Format is null ? 0 : HasFormat) | (traits.Dhash is null ? 0 : HasDhash)));

		if (traits.Format is { } format)
			streams[FixerStream.TraitFormat].Number(formats.Index(format));

		if (traits.Dhash is { } dhash)
			streams[FixerStream.TraitDhash].Dhash(dhash);
	}

	private static TextureTraits ReadTraits(ReadStreams streams, StringTable formats)
	{
		var flags = streams[FixerStream.TraitFlags].Byte();
		if ((flags & ~(HasFormat | HasDhash)) != 0)
			throw ByteCursor.Corrupt("A texture in the fixer data has an unknown flag.");

		return new TextureTraits
		{
			Format = (flags & HasFormat) != 0 ? formats[streams[FixerStream.TraitFormat].Count()] : null,
			Dhash = (flags & HasDhash) != 0 ? streams[FixerStream.TraitDhash].Dhash() : null,
		};
	}
}
