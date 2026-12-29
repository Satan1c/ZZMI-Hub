namespace ZZMI_Hub.Core.Buffers.Dumps;

internal sealed class DrawRanges
{
	private readonly List<DrawRange> _ranges = [];
	private int? _first;

	public IReadOnlyList<DrawRange> All => _ranges;

	public void Read(string key, string value)
	{
		int? number = int.TryParse(value, out var parsed) ? parsed : null;

		if (key.Equals("first index", StringComparison.OrdinalIgnoreCase))
		{
			_first = number;
			return;
		}

		if (!key.Equals("index count", StringComparison.OrdinalIgnoreCase))
			return;

		if (_first is >= 0 and var first && number is > 0 and var count)
			_ranges.Add(new DrawRange(first, count));

		_first = null;
	}
}
