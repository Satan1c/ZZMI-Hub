namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed class HandedTextures(string prefix, string list)
{
	private readonly Dictionary<string, string> _slots = new(StringComparer.OrdinalIgnoreCase);

	public static HandedTextures[] Families() =>
	[
		new(@"Resource\ZZMI\", @"CommandList\ZZMI\SetTextures"),
		new(@"Resource\RabbitFX\", @"CommandList\RabbitFX\SetTextures"),
	];

	public bool Has(string key) => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

	public bool IsList(string name) => name.Equals(list, StringComparison.OrdinalIgnoreCase);

	public void Hand(string key, string shown) => _slots[key[prefix.Length..]] = shown;

	public void BindTo(GamePart part, IDictionary<string, string> bound)
	{
		foreach (var (register, slot) in MainTextures.Slots.Concat(part.Glow))
		{
			if (_slots.TryGetValue(slot, out var shown))
				bound[$"ps-t{register}"] = shown;
		}

		if (AllGlowIsBlack())
			foreach (var register in part.Glow.Keys)
				bound[$"ps-t{register}"] = Resources.Black;

		_slots.Clear();
	}

	private bool AllGlowIsBlack()
	{
		var glow = _slots.Where(s => !MainTextures.Slots.Values.Contains(s.Key, StringComparer.OrdinalIgnoreCase)).ToList();

		return glow.Count > 0 && glow.All(s => s.Value == Resources.Black);
	}
}
