namespace ZZMI_Hub.Core.Ini.Syntax;

public enum BranchKind
{
	If,
	ElseIf,
	Else,
}

public sealed class IniBranch(BranchKind kind, string? condition)
{
	public BranchKind Kind { get; } = kind;

	public string? Condition
	{
		get;
		set
		{
			field = value;
			Source?.Touch();
		}
	} = condition;

	public List<IniNode> Body { get; } = [];

	public int Line { get; set; }

	public SourceLine? Source { get; init; }

	public IniBranch Clone(bool asNew = true)
	{
		var copy = new IniBranch(Kind, Condition) { Line = Line, Source = Source?.Clone(asNew) };
		copy.Body.AddRange(Body.Select(node => node.Clone(asNew)));
		return copy;
	}
}

public sealed class IniConditional : IniNode
{
	public List<IniBranch> Branches { get; } = [];

	public IniBranch? Else => Branches.LastOrDefault(b => b.Kind == BranchKind.Else);

	public SourceLine? EndSource { get; set; }

	public override IniConditional Clone(bool asNew = true)
	{
		var copy = new IniConditional { Line = Line, EndSource = EndSource?.Clone(asNew) };
		copy.Branches.AddRange(Branches.Select(b => b.Clone(asNew)));
		return copy;
	}
}
