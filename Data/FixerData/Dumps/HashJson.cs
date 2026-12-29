using System.Text.Json;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Dumps;

public static class HashJson
{
	public static List<ComponentSnapshot>? Read(string json, Action<string>? skipped = null)
	{
		try
		{
			return JsonSerializer.Deserialize(json, HashJsonContext.Default.ListHashJsonComponent) is { } components
				? Named(components, skipped).Select(raw => Snapshot(raw, skipped)).ToList()
				: null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static List<DumpTexture>? ReadTextures(string json, Action<string>? skipped = null)
	{
		try
		{
			return JsonSerializer.Deserialize(json, HashJsonContext.Default.ListHashJsonTextures)?
				.Where(raw => !string.IsNullOrEmpty(raw?.ComponentName))
				.SelectMany(raw => Textures(raw, skipped))
				.ToList();
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static IEnumerable<DumpTexture> Textures(HashJsonTextures raw, Action<string>? skipped)
	{
		foreach (var (hash, entry) in raw.Textures ?? [])
		{
			if (TryRead(entry, out var texture))
				yield return new DumpTexture(raw.ComponentName, hash, texture?.Dhash, NullIfEmpty(texture?.Format));
			else
				skipped?.Invoke($"texture {hash}: not in the form hash.json has it");
		}
	}

	private static bool TryRead(JsonElement entry, out HashJsonTexture? texture)
	{
		try
		{
			texture = entry.Deserialize(HashJsonContext.Default.HashJsonTexture);
			return true;
		}
		catch (JsonException)
		{
			texture = null;
			return false;
		}
	}

	private static IEnumerable<HashJsonComponent> Named(List<HashJsonComponent> components, Action<string>? skipped)
	{
		for (var i = 0; i < components.Count; i++)
		{
			if (!string.IsNullOrEmpty(components[i]?.ComponentName))
				yield return components[i];
			else
				skipped?.Invoke($"component {i + 1} has no name");
		}
	}

	private static ComponentSnapshot Snapshot(HashJsonComponent raw, Action<string>? skipped) => new()
	{
		Name = raw.ComponentName,
		Ib = Hash(raw.Ib) ?? "",
		Position = Hash(raw.PositionVb),
		Blend = Hash(raw.BlendVb),
		Texcoord = Hash(raw.TexcoordVb),
		Draw = Hash(raw.DrawVb),
		Parts = Parts(raw, skipped),
	};

	private static List<PartSnapshot> Parts(HashJsonComponent raw, Action<string>? skipped)
	{
		var starts = raw.ObjectIndexes ?? [0];
		return starts.Select((first, i) => new PartSnapshot
		{
			Class = raw.ObjectClassifications?.ElementAtOrDefault(i) ?? ((char)('A' + i)).ToString(),
			Classified = raw.ObjectClassifications?.ElementAtOrDefault(i) is not null,
			FirstIndex = first,
			IndexCount = DeclaredCount(raw, i),
			Textures = Slots(raw, i, skipped),
		}).ToList();
	}

	private static List<TextureSlot> Slots(HashJsonComponent raw, int part, Action<string>? skipped)
	{
		var triples = TextureList(raw, part, skipped);
		if (triples.Any(IsNull))
			skipped?.Invoke($"{raw.ComponentName} has a null texture hash");

		if (triples.Any(IsTooShort))
			skipped?.Invoke($"{raw.ComponentName} has a texture without all of slot, extension and hash");

		return triples
			.Where(t => !IsNull(t) && !IsTooShort(t))
			.Select(t => new TextureSlot { Slot = t![0]!, Extension = t[1]!, Hash = Hash(t[2]) ?? "" })
			.ToList();
	}

	private static List<List<string?>?> TextureList(HashJsonComponent raw, int part, Action<string>? skipped)
	{
		if (raw.TextureHashes is not { } lists || part >= lists.Count)
			return [];

		if (lists[part] is { } triples)
			return triples;

		skipped?.Invoke($"{raw.ComponentName} has a null texture list for part {part + 1}");
		return [];
	}

	private static bool IsNull(List<string?>? triple) => triple is null || triple.Contains(null);

	private static bool IsTooShort(List<string?>? triple) => triple?.Count < 3;

	private static int? DeclaredCount(HashJsonComponent raw, int part) =>
		raw.ObjectIndexCounts?.ElementAtOrDefault(part) is > 0 and var count ? count : null;

	private static string? Hash(string? value) => NullIfEmpty(value)?.ToLowerInvariant();

	private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
