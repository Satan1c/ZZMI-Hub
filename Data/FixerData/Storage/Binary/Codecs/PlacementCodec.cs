using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Codecs;

internal static class PlacementCodec
{
	private const int AxisCount = 3;

	public static void Write(WriteStreams streams, ComponentSnapshot component)
	{
		float[] angles = component.Rotation is { } rotation ? [rotation.X, rotation.Y, rotation.Z] : [];
		float[] distances = component.Offset is { } offset ? [offset.X, offset.Y, offset.Z] : [];
		var mask = MaskOf(angles) | MaskOf(distances) << AxisCount;
		streams[FixerStream.LodAxes].Byte((byte)mask);

		foreach (var angle in angles.Where(angle => angle != 0))
			streams[FixerStream.LodAngle].Float(angle);

		foreach (var distance in distances.Where(distance => distance != 0))
			streams[FixerStream.LodOffset].Float(distance);
	}

	public static void Read(ReadStreams streams, ComponentSnapshot component)
	{
		var mask = streams[FixerStream.LodAxes].Byte();
		if (mask >> (2 * AxisCount) != 0)
			throw ByteCursor.Corrupt("A LoD component is placed along an axis that does not exist.");

		var angles = Values(streams[FixerStream.LodAngle], mask);
		var distances = Values(streams[FixerStream.LodOffset], mask >> AxisCount);

		component.Rotation = (mask & 7) == 0 ? null : new LodRotation { X = angles[0], Y = angles[1], Z = angles[2] };
		component.Offset = (mask >> AxisCount & 7) == 0 ? null : new LodOffset { X = distances[0], Y = distances[1], Z = distances[2] };
	}

	private static int MaskOf(float[] values) =>
		Enumerable.Range(0, values.Length).Where(i => values[i] != 0).Aggregate(0, (bits, i) => bits | 1 << i);

	private static float[] Values(ByteCursor stream, int mask)
	{
		var values = new float[AxisCount];
		for (var i = 0; i < AxisCount; i++)
		{
			if ((mask >> i & 1) != 0)
				values[i] = stream.Float();
		}

		return values;
	}
}
