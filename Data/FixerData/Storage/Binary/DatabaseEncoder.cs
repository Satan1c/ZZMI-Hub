using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Components;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary;

internal sealed class DatabaseEncoder
{
	private readonly FixerTables _tables;
	private readonly WriteStreams _streams;
	private readonly Encoder _components;
	private readonly TransitionEncoder _transitions;

	public DatabaseEncoder(FixerTables tables, WriteStreams streams)
	{
		_tables = tables;
		_streams = streams;
		_components = new Encoder(tables, streams);
		_transitions = new TransitionEncoder(tables, streams);
	}

	public void Write(FixerDatabase database)
	{
		var header = _streams[FixerStream.Header];
		header.Number(database.Schema);
		header.Signed(database.Generated.ToUnixTimeSeconds());
		header.Signed((long)database.Generated.Offset.TotalMinutes);
		header.Number(database.Characters.Count);

		foreach (var character in database.Characters)
			WriteCharacter(character);

		header.Number(database.SharedHashes.Count);
		foreach (var hash in database.SharedHashes)
			_streams[FixerStream.SharedHash].Hash(hash);

		TextureTraitsCodec.Write(_streams, _tables.ComponentNames, database.Characters);
	}

	private void WriteCharacter(CharacterHistory character)
	{
		_streams[FixerStream.CharacterName].Number(_tables.CharacterNames.Index(character.Name));

		WriteVersions(character.Versions);
		_transitions.Write(character.Transitions);
		WriteLods(character);
	}

	private void WriteVersions(List<CharacterVersion> versions)
	{
		_streams[FixerStream.VersionCount].Number(versions.Count);

		long previousDay = 0;
		for (var i = 0; i < versions.Count; i++)
		{
			var version = versions[i];
			var day = DayCodec.ToDay(version.Date);

			_streams[FixerStream.VersionIndex].Signed(version.Index - (long)i);
			_streams[FixerStream.VersionDay].Signed(day - previousDay);
			_streams[FixerStream.VersionComponentCount].Number(version.Components.Count);

			var previous = ComponentLookup.OfLast(versions[..i]);
			foreach (var component in version.Components)
				_components.Write(component, previous.GetValueOrDefault(component.Name), Kind.Version);

			previousDay = day;
		}
	}

	private void WriteLods(CharacterHistory character)
	{
		_streams[FixerStream.LodCount].Number(character.Lods.Count);

		var latest = ComponentLookup.OfLast(character.Versions);
		var above = new Dictionary<string, ComponentSnapshot>();
		foreach (var lod in character.Lods)
		{
			_streams[FixerStream.LodLevel].Number(lod.Level);
			_streams[FixerStream.LodComponentCount].Number(lod.Components.Count);

			foreach (var component in lod.Components)
			{
				_components.Write(component, above.GetValueOrDefault(component.Name) ?? latest.GetValueOrDefault(component.Name), Kind.Lod);
				PlacementCodec.Write(_streams, component);
				BoneRemapCodec.Write(_streams, component);
			}

			above = ComponentLookup.ByName(lod.Components);
		}
	}
}
