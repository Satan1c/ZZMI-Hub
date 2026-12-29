using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Components;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary;

internal sealed class DatabaseDecoder
{
	private readonly FixerTables _tables;
	private readonly ReadStreams _streams;
	private readonly Decoder _components;
	private readonly TransitionDecoder _transitions;

	public DatabaseDecoder(FixerTables tables, ReadStreams streams)
	{
		_tables = tables;
		_streams = streams;
		_components = new Decoder(tables, streams);
		_transitions = new TransitionDecoder(tables, streams);
	}

	public long Spent => _components.Spent;

	public FixerDatabase Read(byte format = BinaryLayout.Version)
	{
		var header = _streams[FixerStream.Header];
		var database = new FixerDatabase
		{
			Schema = header.Count(),
			Source = _tables.Source,
			Generated = DateTimeOffset.FromUnixTimeSeconds(header.Signed()).ToOffset(TimeSpan.FromMinutes(header.Signed())),
		};

		for (var i = header.Count(); i > 0; i--)
			database.Characters.Add(ReadCharacter());

		if (format > BinaryLayout.LastWithoutShared)
		{
			for (var i = header.Count(); i > 0; i--)
				database.SharedHashes.Add(_streams[FixerStream.SharedHash].Hash());
		}

		if (format > BinaryLayout.LastWithoutTraits)
			TextureTraitsCodec.Read(_streams, _tables.ComponentNames, database.Characters, _components.Budget);

		return database;
	}

	private CharacterHistory ReadCharacter()
	{
		var character = new CharacterHistory { Name = _tables.CharacterNames[_streams[FixerStream.CharacterName].Count()] };

		character.Versions = ReadVersions();
		character.Transitions = _transitions.Read();
		character.Lods = ReadLods(character.Versions);

		return character;
	}

	private List<CharacterVersion> ReadVersions()
	{
		var versions = new List<CharacterVersion>();
		long day = 0;

		for (var i = _streams[FixerStream.VersionCount].Count(); i > 0; i--)
		{
			day += _streams[FixerStream.VersionDay].Signed();
			var version = new CharacterVersion
			{
				Index = ByteCursor.Narrow(versions.Count + _streams[FixerStream.VersionIndex].Signed()),
				Date = DayCodec.FromDay(day),
			};

			var previous = ComponentLookup.OfLast(versions);
			for (var components = _streams[FixerStream.VersionComponentCount].Count(); components > 0; components--)
				version.Components.Add(_components.Read(name => previous.GetValueOrDefault(name), Kind.Version));

			versions.Add(version);
		}

		return versions;
	}

	private List<LodLevel> ReadLods(List<CharacterVersion> versions)
	{
		var lods = new List<LodLevel>();
		var latest = ComponentLookup.OfLast(versions);
		var above = new Dictionary<string, ComponentSnapshot>();

		for (var i = _streams[FixerStream.LodCount].Count(); i > 0; i--)
		{
			var lod = new LodLevel { Level = _streams[FixerStream.LodLevel].Count() };

			for (var components = _streams[FixerStream.LodComponentCount].Count(); components > 0; components--)
			{
				var component = _components.Read(name => above.GetValueOrDefault(name) ?? latest.GetValueOrDefault(name), Kind.Lod);
				PlacementCodec.Read(_streams, component);
				BoneRemapCodec.Read(_streams, component, _components.Budget);
				lod.Components.Add(component);
			}

			above = ComponentLookup.ByName(lod.Components);
			lods.Add(lod);
		}

		return lods;
	}
}
