using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Components;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal sealed class TransitionEncoder(FixerTables tables, WriteStreams streams)
{
	public void Write(List<VersionTransition> transitions)
	{
		streams[FixerStream.TransitionCount].Number(transitions.Count);

		foreach (var transition in transitions)
		{
			streams[FixerStream.TransitionFrom].Number(transition.From);
			streams[FixerStream.TransitionTo].Number(transition.To);
			streams[FixerStream.StepCount].Number(transition.Components.Count);

			foreach (var step in transition.Components)
				WriteStep(step);
		}
	}

	private void WriteStep(ComponentTransition step)
	{
		streams[FixerStream.StepFrom].Number(tables.ComponentNames.Index(step.From));
		streams[FixerStream.TargetCount].Number(step.Targets.Count);

		foreach (var target in step.Targets)
		{
			streams[FixerStream.TargetComponent].Number(tables.ComponentNames.Index(target.Component));
			WriteBones(target.Bones);
			WriteFlows(target.Parts);
		}
	}

	private void WriteBones(Dictionary<int, BoneLink> bones)
	{
		var ordered = bones.OrderBy(bone => bone.Key).ToList();

		WriteKeys(ordered);
		WriteShares(ordered);
	}

	private void WriteKeys(List<KeyValuePair<int, BoneLink>> ordered)
	{
		streams[FixerStream.BoneCount].Number(ordered.Count);

		long previousKey = 0;
		foreach (var (key, link) in ordered)
		{
			streams[FixerStream.BoneKeyGap].Number(key - previousKey);
			streams[FixerStream.BoneTargetDelta].Signed(link.To - (long)key);
			previousKey = key;
		}
	}

	private void WriteShares(List<KeyValuePair<int, BoneLink>> ordered)
	{
		var partial = ordered.Select((bone, place) => (Place: place, Units: ShareUnits(bone.Value.Share))).Where(share => share.Units != BinaryLayout.ShareScale).ToList();
		streams[FixerStream.BoneException].Number(partial.Count);

		var previousPlace = 0;
		foreach (var (place, units) in partial)
		{
			streams[FixerStream.BoneException].Number(place - previousPlace);
			streams[FixerStream.BoneException].Number(units);
			previousPlace = place;
		}
	}

	private void WriteFlows(List<PartFlow> flows)
	{
		streams[FixerStream.FlowCount].Number(flows.Count);

		foreach (var flow in flows)
		{
			streams[FixerStream.FlowFrom].Byte((byte)PartClasses.Offset(flow.From));
			streams[FixerStream.FlowTo].Byte((byte)PartClasses.Offset(flow.To));
			streams[FixerStream.FlowVertices].Number(flow.Vertices);
		}
	}

	internal static long ShareUnits(double share)
	{
		var units = Math.Round(share * BinaryLayout.ShareScale);
		return units is >= 0 and <= int.MaxValue ? (long)units : throw Unstorable.Because("bone share", share);
	}
}
