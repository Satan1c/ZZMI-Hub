using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Components;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Tables;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal sealed class TransitionDecoder(FixerTables tables, ReadStreams streams)
{
	public List<VersionTransition> Read()
	{
		var transitions = new List<VersionTransition>();

		for (var i = streams[FixerStream.TransitionCount].Count(); i > 0; i--)
		{
			var transition = new VersionTransition
			{
				From = streams[FixerStream.TransitionFrom].Count(),
				To = streams[FixerStream.TransitionTo].Count(),
			};

			for (var steps = streams[FixerStream.StepCount].Count(); steps > 0; steps--)
				transition.Components.Add(ReadStep());

			transitions.Add(transition);
		}

		return transitions;
	}

	private ComponentTransition ReadStep()
	{
		var step = new ComponentTransition { From = tables.ComponentNames[streams[FixerStream.StepFrom].Count()] };

		for (var i = streams[FixerStream.TargetCount].Count(); i > 0; i--)
		{
			var component = tables.ComponentNames[streams[FixerStream.TargetComponent].Count()];
			step.Targets.Add(new ComponentTarget { Component = component, Bones = ReadBones(), Parts = ReadFlows() });
		}

		return step;
	}

	private Dictionary<int, BoneLink> ReadBones()
	{
		var links = new List<(int Key, BoneLink Link)>();
		long key = 0;

		for (var i = streams[FixerStream.BoneCount].Count(); i > 0; i--)
		{
			key += streams[FixerStream.BoneKeyGap].Number();
			var to = key + streams[FixerStream.BoneTargetDelta].Signed();
			links.Add((ByteCursor.Narrow(key), new BoneLink { To = ByteCursor.Narrow(to), Share = 1 }));
		}

		ApplyPartialShares(links);

		var bones = new Dictionary<int, BoneLink>();
		foreach (var (bone, link) in links)
			if (!bones.TryAdd(bone, link))
				throw ByteCursor.Corrupt("A bone map in the fixer data lists a bone twice.");

		return bones;
	}

	private void ApplyPartialShares(List<(int Key, BoneLink Link)> links)
	{
		var exceptions = streams[FixerStream.BoneException];
		long place = 0;

		for (var i = exceptions.Count(); i > 0; i--)
		{
			place += exceptions.Number();
			var units = exceptions.Number();

			if ((ulong)place >= (ulong)links.Count)
				throw ByteCursor.Corrupt("A bone share in the fixer data belongs to no bone.");

			links[(int)place].Link.Share = (double)units / BinaryLayout.ShareScale;
		}
	}

	private List<PartFlow> ReadFlows()
	{
		var flows = new List<PartFlow>();

		for (var i = streams[FixerStream.FlowCount].Count(); i > 0; i--)
		{
			flows.Add(new PartFlow
			{
				From = PartClasses.FromOffset(streams[FixerStream.FlowFrom].Byte()),
				To = PartClasses.FromOffset(streams[FixerStream.FlowTo].Byte()),
				Vertices = streams[FixerStream.FlowVertices].Count(),
			});
		}

		return flows;
	}
}
