using System.Collections.Frozen;

namespace ZZMI_Hub.Core.Textures.Decoding;

internal readonly record struct Bc6HField(int Channel, int Point, int First, int Last)
{
	public int Length => Math.Abs(Last - First) + 1;

	public int Step => Last >= First ? 1 : -1;
}

internal sealed class Bc6HMode
{
	private const string Points = "wxyz";
	private const string Channels = "rgb";

	public static readonly FrozenDictionary<int, Bc6HMode> ByCode = new Dictionary<int, Bc6HMode>
	{
		[0b00] = new(2, 10, [5, 5, 5], "gy4 by4 bz4 rw0-9 gw0-9 bw0-9 rx0-4 gz4 gy0-3 gx0-4 bz0 gz0-3 bx0-4 bz1 by0-3 ry0-4 bz2 rz0-4 bz3"),
		[0b01] = new(2, 7, [6, 6, 6], "gy5 gz4 gz5 rw0-6 bz0 bz1 by4 gw0-6 by5 bz2 gy4 bw0-6 bz3 bz5 bz4 rx0-5 gy0-3 gx0-5 gz0-3 bx0-5 by0-3 ry0-5 rz0-5"),
		[0b00010] = new(2, 11, [5, 4, 4], "rw0-9 gw0-9 bw0-9 rx0-4 rw10 gy0-3 gx0-3 gw10 bz0 gz0-3 bx0-3 bw10 bz1 by0-3 ry0-4 bz2 rz0-4 bz3"),
		[0b00110] = new(2, 11, [4, 5, 4], "rw0-9 gw0-9 bw0-9 rx0-3 rw10 gz4 gy0-3 gx0-4 gw10 gz0-3 bx0-3 bw10 bz1 by0-3 ry0-3 bz0 bz2 rz0-3 gy4 bz3"),
		[0b01010] = new(2, 11, [4, 4, 5], "rw0-9 gw0-9 bw0-9 rx0-3 rw10 by4 gy0-3 gx0-3 gw10 bz0 gz0-3 bx0-4 bw10 by0-3 ry0-3 bz1 bz2 rz0-3 bz4 bz3"),
		[0b01110] = new(2, 9, [5, 5, 5], "rw0-8 by4 gw0-8 gy4 bw0-8 bz4 rx0-4 gz4 gy0-3 gx0-4 bz0 gz0-3 bx0-4 bz1 by0-3 ry0-4 bz2 rz0-4 bz3"),
		[0b10010] = new(2, 8, [6, 5, 5], "rw0-7 gz4 by4 gw0-7 bz2 gy4 bw0-7 bz3 bz4 rx0-5 gy0-3 gx0-4 bz0 gz0-3 bx0-4 bz1 by0-3 ry0-5 rz0-5"),
		[0b10110] = new(2, 8, [5, 6, 5], "rw0-7 bz0 by4 gw0-7 gy5 gy4 bw0-7 gz5 bz4 rx0-4 gz4 gy0-3 gx0-5 gz0-3 bx0-4 bz1 by0-3 ry0-4 bz2 rz0-4 bz3"),
		[0b11010] = new(2, 8, [5, 5, 6], "rw0-7 bz1 by4 gw0-7 by5 gy4 bw0-7 bz5 bz4 rx0-4 gz4 gy0-3 gx0-4 bz0 gz0-3 bx0-5 by0-3 ry0-4 bz2 rz0-4 bz3"),
		[0b11110] = new(2, 6, null, "rw0-5 gz4 bz0 bz1 by4 gw0-5 gy5 by5 bz2 gy4 bw0-5 gz5 bz3 bz5 bz4 rx0-5 gy0-3 gx0-5 gz0-3 bx0-5 by0-3 ry0-5 rz0-5"),
		[0b00011] = new(1, 10, null, "rw0-9 gw0-9 bw0-9 rx0-9 gx0-9 bx0-9"),
		[0b00111] = new(1, 11, [9, 9, 9], "rw0-9 gw0-9 bw0-9 rx0-8 rw10 gx0-8 gw10 bx0-8 bw10"),
		[0b01011] = new(1, 12, [8, 8, 8], "rw0-9 gw0-9 bw0-9 rx0-7 rw11-10 gx0-7 gw11-10 bx0-7 bw11-10"),
		[0b01111] = new(1, 16, [4, 4, 4], "rw0-9 gw0-9 bw0-9 rx0-3 rw15-10 gx0-3 gw15-10 bx0-3 bw15-10"),
	}.ToFrozenDictionary(EqualityComparer<int>.Default);

	private Bc6HMode(int subsets, int endpointBits, int[]? deltaBits, string layout)
	{
		Subsets = subsets;
		EndpointBits = endpointBits;
		DeltaBits = deltaBits;
		Fields = [.. layout.Split(' ').Select(Parse)];
	}

	public int Subsets { get; }

	public int EndpointBits { get; }

	public int[]? DeltaBits { get; }

	public Bc6HField[] Fields { get; }

	public int IndexBits => Subsets == 2 ? 3 : 4;

	private static Bc6HField Parse(string token)
	{
		// rw0-9 means bits 0 to 9 of endpoint w in red; in rw15-10 the highest bit comes first.
		var range = token[2..].Split('-');
		var first = int.Parse(range[0]);

		return new Bc6HField(Channels.IndexOf(token[0]), Points.IndexOf(token[1]), first, range.Length == 2 ? int.Parse(range[1]) : first);
	}
}
