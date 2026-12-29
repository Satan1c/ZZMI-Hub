using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.LodOverrides.Buffers;

internal static class PositionRotation
{
	public static byte[] Place(byte[] data, VertexLayout layout, LodRotation rotation, LodOffset? offset)
	{
		var matrix = new RotationMatrix(rotation);
		var rotated = (byte[])data.Clone();
		var vectors = layout.Elements.Where(e => IsVector(e) && e.Format.Components >= 3).ToList();
		Span<double> values = stackalloc double[4];

		for (var start = 0; start < rotated.Length; start += layout.Stride)
		{
			foreach (var element in vectors)
			{
				var at = rotated.AsSpan(start + element.Offset);
				var component = values[..element.Format.Components];

				ElementCodec.Read(at, element.Format, component);
				matrix.Apply(component);
				if (offset is not null && IsPosition(element))
					Move(component, offset);
				ElementCodec.Write(at, element.Format, component);
			}
		}

		return rotated;
	}

	private static void Move(Span<double> position, LodOffset offset)
	{
		position[0] += offset.X;
		position[1] += offset.Y;
		position[2] += offset.Z;
	}

	private static bool IsVector(VertexElement element) =>
		IsPosition(element) || element.Semantic.ToUpperInvariant() is "NORMAL" or "TANGENT";

	private static bool IsPosition(VertexElement element) => element.Semantic.Equals("POSITION", StringComparison.OrdinalIgnoreCase);
}
