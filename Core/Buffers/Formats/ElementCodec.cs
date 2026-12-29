using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Buffers.Formats;

public static class ElementCodec
{
	private const double UNorm8Max = 255;
	private const double UNorm16Max = 65535;
	private const double SNorm8Max = 127;
	private const double SNorm16Max = 32767;

	public static void RequireSupported(ElementFormat format) => ReadColumn([], 0, format, []);

	public static double[] Read(ReadOnlySpan<byte> source, ElementFormat format)
	{
		var values = new double[format.Components];
		Read(source, format, values);

		return values;
	}

	public static void Read(ReadOnlySpan<byte> source, ElementFormat format, Span<double> destination) =>
		ReadColumn(source, format.ByteSize, format, destination[..format.Components]);

	public static void Write(Span<byte> destination, ElementFormat format, ReadOnlySpan<double> values) =>
		WriteColumn(destination, format.ByteSize, format, values, values.Length);

	public static void ReadColumn(ReadOnlySpan<byte> source, int stride, ElementFormat format, Span<double> values)
	{
		switch (format.Type, format.BitsPerComponent)
		{
			case (ComponentType.Float, 32):
				ReadNumbers<float>(source, stride, format.Components, values);
				break;
			case (ComponentType.Float, 16):
				ReadNumbers<Half>(source, stride, format.Components, values);
				break;
			case (ComponentType.UNorm, 8):
				ReadNumbers<byte>(source, stride, format.Components, values);
				Divide(values, UNorm8Max);
				break;
			case (ComponentType.UNorm, 16):
				ReadNumbers<ushort>(source, stride, format.Components, values);
				Divide(values, UNorm16Max);
				break;
			case (ComponentType.SNorm, 8):
				ReadNumbers<sbyte>(source, stride, format.Components, values);
				DivideSigned(values, SNorm8Max);
				break;
			case (ComponentType.SNorm, 16):
				ReadNumbers<short>(source, stride, format.Components, values);
				DivideSigned(values, SNorm16Max);
				break;
			case (ComponentType.UInt, 8):
				ReadNumbers<byte>(source, stride, format.Components, values);
				break;
			case (ComponentType.UInt, 16):
				ReadNumbers<ushort>(source, stride, format.Components, values);
				break;
			case (ComponentType.UInt, 32):
				ReadNumbers<uint>(source, stride, format.Components, values);
				break;
			case (ComponentType.SInt, 8):
				ReadNumbers<sbyte>(source, stride, format.Components, values);
				break;
			case (ComponentType.SInt, 16):
				ReadNumbers<short>(source, stride, format.Components, values);
				break;
			case (ComponentType.SInt, 32):
				ReadNumbers<int>(source, stride, format.Components, values);
				break;
			default:
				throw new MessageException(MessageCode.UnsupportedFormat, format.Name);
		}
	}

	public static void WriteColumn(Span<byte> destination, int stride, ElementFormat format, ReadOnlySpan<double> values, int valueComponents)
	{
		switch (format.Type, format.BitsPerComponent)
		{
			case (ComponentType.Float, 32):
				WriteFloats<float>(destination, stride, format.Components, values, valueComponents);
				break;
			case (ComponentType.Float, 16):
				WriteFloats<Half>(destination, stride, format.Components, values, valueComponents);
				break;
			case (ComponentType.UNorm, 8):
				WriteIntegers<byte>(destination, stride, format.Components, values, valueComponents, 0, 1, UNorm8Max);
				break;
			case (ComponentType.UNorm, 16):
				WriteIntegers<ushort>(destination, stride, format.Components, values, valueComponents, 0, 1, UNorm16Max);
				break;
			case (ComponentType.SNorm, 8):
				WriteIntegers<sbyte>(destination, stride, format.Components, values, valueComponents, -1, 1, SNorm8Max);
				break;
			case (ComponentType.SNorm, 16):
				WriteIntegers<short>(destination, stride, format.Components, values, valueComponents, -1, 1, SNorm16Max);
				break;
			case (ComponentType.UInt, 8):
				WriteIntegers<byte>(destination, stride, format.Components, values, valueComponents, 0, byte.MaxValue);
				break;
			case (ComponentType.UInt, 16):
				WriteIntegers<ushort>(destination, stride, format.Components, values, valueComponents, 0, ushort.MaxValue);
				break;
			case (ComponentType.UInt, 32):
				WriteIntegers<uint>(destination, stride, format.Components, values, valueComponents, 0, uint.MaxValue);
				break;
			case (ComponentType.SInt, 8):
				WriteIntegers<sbyte>(destination, stride, format.Components, values, valueComponents, sbyte.MinValue, sbyte.MaxValue);
				break;
			case (ComponentType.SInt, 16):
				WriteIntegers<short>(destination, stride, format.Components, values, valueComponents, short.MinValue, short.MaxValue);
				break;
			case (ComponentType.SInt, 32):
				WriteIntegers<int>(destination, stride, format.Components, values, valueComponents, int.MinValue, int.MaxValue);
				break;
			default:
				throw new MessageException(MessageCode.UnsupportedFormat, format.Name);
		}
	}

	private static void ReadNumbers<T>(ReadOnlySpan<byte> source, int stride, int components, Span<double> values)
		where T : unmanaged, INumberBase<T>
	{
		for (var (value, start) = (0, 0); value < values.Length; value += components, start += stride)
		{
			var element = MemoryMarshal.Cast<byte, T>(source.Slice(start, components * Unsafe.SizeOf<T>()));
			for (var i = 0; i < element.Length; i++)
				values[value + i] = double.CreateTruncating(element[i]);
		}
	}

	private static void Divide(Span<double> values, double max)
	{
		for (var i = 0; i < values.Length; i++)
			values[i] /= max;
	}

	private static void DivideSigned(Span<double> values, double max)
	{
		for (var i = 0; i < values.Length; i++)
			values[i] = Math.Max(-1, values[i] / max);
	}

	private static void WriteFloats<T>(Span<byte> destination, int stride, int components, ReadOnlySpan<double> values, int valueComponents)
		where T : unmanaged, INumberBase<T>
	{
		for (var (value, start) = (0, 0); value < values.Length; value += valueComponents, start += stride)
		{
			var element = MemoryMarshal.Cast<byte, T>(destination.Slice(start, components * Unsafe.SizeOf<T>()));
			for (var i = 0; i < element.Length; i++)
				element[i] = i < valueComponents ? T.CreateTruncating(values[value + i]) : T.Zero;
		}
	}

	private static void WriteIntegers<T>(
		Span<byte> destination, int stride, int components, ReadOnlySpan<double> values, int valueComponents, double min, double max, double scale = 1)
		where T : unmanaged, INumberBase<T>
	{
		for (var (value, start) = (0, 0); value < values.Length; value += valueComponents, start += stride)
		{
			var element = MemoryMarshal.Cast<byte, T>(destination.Slice(start, components * Unsafe.SizeOf<T>()));
			for (var i = 0; i < element.Length; i++)
				element[i] = i < valueComponents ? T.CreateTruncating(Math.Round(Math.Clamp(values[value + i], min, max) * scale)) : T.Zero;
		}
	}
}
