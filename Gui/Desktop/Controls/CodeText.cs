using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ZZMI_Hub.Gui.ViewModels.Analysis;
using ZZMI_Hub.Gui.ViewModels.Analysis.Code;

namespace ZZMI_Hub.Gui.Desktop.Controls;

public sealed class CodeText : SelectableTextBlock
{
	public static readonly StyledProperty<IReadOnlyList<CodeSpan>?> SpansProperty =
		AvaloniaProperty.Register<CodeText, IReadOnlyList<CodeSpan>?>(nameof(Spans));

	public static readonly StyledProperty<string?> LineTipProperty =
		AvaloniaProperty.Register<CodeText, string?>(nameof(LineTip));

	private static readonly string?[] RoleClasses =
		[.. Enum.GetValues<Role>().Select(role => role == Role.Plain ? null : $"code-{role}".ToLowerInvariant())];

	private readonly DispatcherTimer _delay = new();
	private int[] _ends = [];
	private string? _tip;

	public CodeText()
	{
		// Avalonia sends pointer events only where a control is painted.
		Background = Brushes.Transparent;
		_delay.Tick += OnDelayElapsed;
	}

	protected override Type StyleKeyOverride => typeof(SelectableTextBlock);

	public IReadOnlyList<CodeSpan>? Spans
	{
		get => GetValue(SpansProperty);
		set => SetValue(SpansProperty, value);
	}

	public string? LineTip
	{
		get => GetValue(LineTipProperty);
		set => SetValue(LineTipProperty, value);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);
		if (change.Property == SpansProperty)
			Rebuild();
	}

	protected override void OnPointerMoved(PointerEventArgs e)
	{
		base.OnPointerMoved(e);
		ShowTip(TipAt(e.GetPosition(this)));
	}

	protected override void OnPointerExited(PointerEventArgs e)
	{
		base.OnPointerExited(e);
		ShowTip(null);
	}

	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnDetachedFromVisualTree(e);
		ShowTip(null);
	}

	private string? TipAt(Point point)
	{
		var local = point - new Point(Padding.Left, Padding.Top);
		var hit = TextLayout.HitTestPoint(local);
		var character = CharacterAt(local, hit.TextPosition);
		if (!hit.IsInside || character >= _ends.LastOrDefault())
			return LineTip;

		var i = 0;
		while (_ends[i] <= character)
			i++;

		return Spans![i].Tip?.Invoke() ?? LineTip;
	}

	private int CharacterAt(Point local, int position) =>
		position > 0 && TextLayout.HitTestTextRange(position - 1, 1).Any(box => box.Contains(local)) ? position - 1 : position;

	private void ShowTip(string? tip)
	{
		if (tip == _tip)
			return;

		_tip = tip;
		_delay.Stop();
		ToolTip.SetIsOpen(this, false);
		ToolTip.SetTip(this, null);

		if (tip is null)
			return;

		_delay.Interval = TimeSpan.FromMilliseconds(ToolTip.GetShowDelay(this));
		_delay.Start();
	}

	private void OnDelayElapsed(object? sender, EventArgs e)
	{
		_delay.Stop();
		ToolTip.SetTip(this, _tip);
		ToolTip.SetIsOpen(this, true);
	}

	private void Rebuild()
	{
		Inlines ??= [];
		Inlines.Clear();
		foreach (var span in Spans ?? [])
			Inlines.Add(Run(span));

		var end = 0;
		_ends = [.. (Spans ?? []).Select(span => end += span.Text.Length)];
	}

	private static Run Run(CodeSpan span)
	{
		var run = new Run(span.Text);
		if (RoleClasses[(int)span.Role] is { } name)
			run.Classes.Add(name);

		return run;
	}
}
