using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed partial class MappingOptionViewModel : OptionViewModel
{
	public MappingOptionViewModel(ApiOption option) : base(option) => Reset();

	public ObservableCollection<BonePairViewModel> Pairs { get; } = [];

	public override bool IsSet => Complete().Any();

	public override string? Value => string.Join(", ", Complete().Select(p => $"{p.From}={p.To}"));

	public override void Reset(string? value = null)
	{
		Pairs.Clear();
		AddPairs(0, value ?? Option.Default ?? "");
		if (Pairs.Count == 0)
			AddPair();
	}

	public BonePairViewModel AddPair()
	{
		var pair = new BonePairViewModel(this);
		Pairs.Add(pair);
		return pair;
	}

	[RelayCommand]
	private void Add() => AddPair();

	[RelayCommand]
	private void Clear()
	{
		Pairs.Clear();
		AddPair();
	}

	[RelayCommand]
	private void RemovePair(BonePairViewModel pair)
	{
		Pairs.Remove(pair);
		if (Pairs.Count == 0)
			AddPair();
	}

	[GeneratedRegex(@"\d+")]
	private static partial Regex NumberRegex();

	internal void Expand(BonePairViewModel pair, string text)
	{
		var at = Pairs.IndexOf(pair);
		Pairs.RemoveAt(at);
		if (AddPairs(at, text) == 0)
			Pairs.Insert(at, new BonePairViewModel(this));
	}

	private int AddPairs(int at, string text)
	{
		var numbers = NumberRegex().Matches(text).Select(m => m.Value).ToList();
		for (var i = 0; i < numbers.Count; i += 2)
			Pairs.Insert(at + i / 2, new BonePairViewModel(this, numbers[i], i + 1 < numbers.Count ? numbers[i + 1] : ""));

		return (numbers.Count + 1) / 2;
	}

	private IEnumerable<BonePairViewModel> Complete() => Pairs.Where(p => p.From.Length > 0 && p.To.Length > 0);
}

public sealed partial class BonePairViewModel(MappingOptionViewModel owner, string from = "", string to = "") : ObservableObject
{
	[ObservableProperty]
	public partial string From { get; set; } = from;

	[ObservableProperty]
	public partial string To { get; set; } = to;

	partial void OnFromChanged(string value)
	{
		if (!IsNumber(value))
			owner.Expand(this, value);
	}

	partial void OnToChanged(string value)
	{
		if (!IsNumber(value))
			owner.Expand(this, From + " " + value);
	}

	private static bool IsNumber(string text) => text.All(char.IsAsciiDigit);
}
