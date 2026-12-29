using System.Text.RegularExpressions;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Planning;

public sealed partial class BoneMap
{
	private const int DirectLimit = 1024;

	private readonly Dictionary<int, int> _map;
	private readonly int[] _direct;

	private BoneMap(Dictionary<int, int> map)
	{
		_map = map;
		_direct = Enumerable.Range(0, DirectLimit).ToArray();
		foreach (var (from, to) in map)
		{
			if ((uint)from < DirectLimit)
				_direct[from] = to;
		}
	}

	public static readonly BoneMap Identity = new([]);

	public static BoneMap Of(IReadOnlyDictionary<int, int> pairs) => new(pairs.ToDictionary(p => p.Key, p => p.Value));

	public bool IsIdentity => _map.All(pair => pair.Key == pair.Value);

	public int this[int bone] => (uint)bone < DirectLimit ? _direct[bone] : _map.GetValueOrDefault(bone, bone);

	[GeneratedRegex(@"(?<from>\d+)\s*(?:=|:|->|→)\s*(?<to>\d+)")]
	private static partial Regex PairRegex();

	public static BoneMap Parse(string text)
	{
		var pairs = PairRegex().Matches(text).Select(m => (From: int.Parse(m.Groups["from"].Value), To: int.Parse(m.Groups["to"].Value))).ToList();
		if (pairs.Count == 0)
			throw new MessageException(MessageCode.NoBonePairs, text);

		if (pairs.GroupBy(p => p.From).FirstOrDefault(g => g.Count() > 1) is { } twice)
			throw new MessageException(MessageCode.BoneMappedTwice, twice.Key);

		return new BoneMap(pairs.ToDictionary(p => p.From, p => p.To));
	}

	public static BoneMap Compose(IEnumerable<IReadOnlyDictionary<int, BoneLink>> links) =>
		Compose(links, []);

	public static BoneMap Compose(IEnumerable<IReadOnlyDictionary<int, BoneLink>> before, IReadOnlyDictionary<int, BoneLink> split, IEnumerable<IReadOnlyDictionary<int, BoneLink>> after) =>
		Compose(before.Append(split), after);

	private static BoneMap Compose(IEnumerable<IReadOnlyDictionary<int, BoneLink>> sparse, IEnumerable<IReadOnlyDictionary<int, BoneLink>> carried)
	{
		var map = new Dictionary<int, int>();
		foreach (var step in sparse)
			map = Apply(map, step, addKeys: true);

		foreach (var step in carried)
			map = Apply(map, step, addKeys: false);

		return map.Count == 0 ? Identity : new BoneMap(map);
	}

	private static Dictionary<int, int> Apply(Dictionary<int, int> map, IReadOnlyDictionary<int, BoneLink> step, bool addKeys)
	{
		var next = map.ToDictionary(pair => pair.Key, pair => Through(step, pair.Value));
		if (!addKeys)
			return next;

		foreach (var (bone, link) in step)
			next.TryAdd(bone, link.To);

		return next;
	}

	private static int Through(IReadOnlyDictionary<int, BoneLink> step, int bone) => step.TryGetValue(bone, out var link) ? link.To : bone;

	public override string ToString() =>
		string.Join(", ", _map.Where(p => p.Key != p.Value).OrderBy(p => p.Key).Select(p => $"{p.Key}→{p.Value}"));
}
