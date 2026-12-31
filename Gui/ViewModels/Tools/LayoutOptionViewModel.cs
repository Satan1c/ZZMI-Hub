using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZZMI_Hub.Core.Buffers.Formats;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Gui.ViewModels.Tools;

public sealed partial class LayoutOptionViewModel : OptionViewModel
{
	public LayoutOptionViewModel(ApiOption option) : base(option)
	{
		Elements.CollectionChanged += (_, e) =>
		{
			foreach (var element in e.NewItems?.OfType<LayoutElementViewModel>() ?? [])
				element.PropertyChanged += (_, _) => Repack();

			Repack();
		};

		Reset();
	}

	public static IReadOnlyList<string> Semantics { get; } = ["POSITION", "NORMAL", "TANGENT", "COLOR", "TEXCOORD", "BLENDWEIGHTS", "BLENDWEIGHT", "BLENDINDICES"];

	public static IReadOnlyList<FormatChoice> Formats { get; } = [.. ElementFormat.All.Select(f => new FormatChoice(f, ElementFormat.Parse(f).Label))];

	public ObservableCollection<LayoutElementViewModel> Elements { get; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(StrideLabel))]
	public partial int Stride { get; private set; }

	public string StrideLabel => $"Stride {Plural.Count(Stride, "byte", "bytes")}";

	public override bool IsSet => Elements.Count > 0 && Elements.All(e => e.IsValid);

	public override string? Value => string.Join(", ", Elements.Select(e => e.Spec));

	public override void Reset(string? value = null)
	{
		Elements.Clear();
		if (!string.IsNullOrWhiteSpace(value ?? Option.Default) && TryParse(value ?? Option.Default!) is { } layout)
		{
			foreach (var element in layout.Elements)
				Elements.Add(new LayoutElementViewModel(element.Semantic, element.SemanticIndex, element.Format.Name));
		}
	}

	[RelayCommand]
	private void AddElement() => Elements.Add(new LayoutElementViewModel("TEXCOORD", 0, "R16G16_FLOAT"));

	[RelayCommand]
	private void RemoveElement(LayoutElementViewModel element) => Elements.Remove(element);

	private void Repack()
	{
		var offset = 0;
		var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (var element in Elements)
		{
			element.Offset = offset;
			offset += element.Size;
			element.Index = counts.GetValueOrDefault(element.Semantic);
			counts[element.Semantic] = element.Index + 1;
		}

		Stride = offset;
		OnPropertyChanged(nameof(Value));
	}

	private static VertexLayout? TryParse(string spec)
	{
		try
		{
			return LayoutSpec.Parse(spec);
		}
		catch (MessageException)
		{
			return null;
		}
	}
}

public sealed record FormatChoice(string Name, string Label);

public sealed partial class LayoutElementViewModel(string semantic, int index, string format) : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Spec), nameof(IsValid))]
	public partial string Semantic { get; set; } = semantic;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Spec))]
	public partial int Index { get; set; } = index;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Spec), nameof(IsValid), nameof(Size))]
	public partial string Format { get; set; } = format;

	[ObservableProperty]
	public partial int Offset { get; set; }

	public bool IsValid => !string.IsNullOrWhiteSpace(Semantic) && ElementFormat.TryParse(Format, out _);

	public int Size => ElementFormat.TryParse(Format, out var format) ? format.ByteSize : 0;

	public string Spec => $"{Semantic.Trim().ToUpperInvariant()}{Index}:{Format.Trim().ToUpperInvariant()}";
}
