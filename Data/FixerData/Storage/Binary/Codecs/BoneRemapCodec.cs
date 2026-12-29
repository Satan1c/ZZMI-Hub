using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal static class BoneRemapCodec
{
	public static void Write(WriteStreams streams, ComponentSnapshot component)
	{
		var remap = component.BoneRemap?.OrderBy(entry => entry.Key).ToList() ?? [];
		streams[FixerStream.LodRemapCount].Number(remap.Count);

		foreach (var (dropped, targets) in remap)
		{
			streams[FixerStream.LodRemapDropped].Number(dropped);
			streams[FixerStream.LodRemapTargets].Number(targets.Count);

			foreach (var target in targets)
				WriteTarget(streams, target, targets.Count > 1);
		}
	}

	public static void Read(ReadStreams streams, ComponentSnapshot component, DecodeBudget budget)
	{
		var remap = new SortedDictionary<int, IReadOnlyList<BoneLink>>();

		for (var count = streams[FixerStream.LodRemapCount].Count(); count > 0; count--)
		{
			var dropped = streams[FixerStream.LodRemapDropped].Count();
			if (!remap.TryAdd(dropped, ReadTargets(streams, budget)))
				throw ByteCursor.Corrupt("A LoD component remaps the same bone twice.");
		}

		component.BoneRemap = remap.Count == 0 ? null : remap;
	}

	private static void WriteTarget(WriteStreams streams, BoneLink target, bool shared)
	{
		streams[FixerStream.LodRemapKept].Number(target.To);
		if (shared)
			streams[FixerStream.LodRemapShare].Number(TransitionEncoder.ShareUnits(target.Share));
	}

	private static List<BoneLink> ReadTargets(ReadStreams streams, DecodeBudget budget)
	{
		var count = streams[FixerStream.LodRemapTargets].Count();
		budget.Spend(ModelSize.RemapWeight(count));
		if (count == 0)
			throw ByteCursor.Corrupt("A LoD component remaps a bone to nothing.");

		var targets = new List<BoneLink>();
		for (var i = 0; i < count; i++)
		{
			var kept = streams[FixerStream.LodRemapKept].Count();
			var share = count == 1 ? 1 : (double)streams[FixerStream.LodRemapShare].Number() / BinaryLayout.ShareScale;
			targets.Add(new BoneLink { To = kept, Share = share });
		}

		return targets;
	}
}
