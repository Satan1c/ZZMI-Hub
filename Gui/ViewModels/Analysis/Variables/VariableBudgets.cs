namespace ZZMI_Hub.Gui.ViewModels.Analysis.Variables;

public readonly record struct VariableBudgets(int Name, int Where, int States = int.MaxValue, double StatesWidth = double.PositiveInfinity)
{
	private const int MinName = 8;
	private const int MinStates = 12;
	private const double StatesShare = 0.3;
	private const double NameShare = 0.6;

	public static readonly VariableBudgets Unbounded = new(int.MaxValue, int.MaxValue);

	public static VariableBudgets For(double chars, ColumnWidths widest)
	{
		var states = Math.Min(widest.States, Math.Max(MinStates, (int)(Math.Max(chars - widest.Scope, 0) * StatesShare)));
		var room = (int)Math.Max(chars - widest.Scope - states, 0);

		var name = Math.Max(Math.Min(widest.Name, (int)(room * NameShare)), MinName);
		var where = Math.Max(room - name, MinName);

		if (where > widest.Where)
		{
			where = Math.Max(widest.Where, MinName);
			name = Math.Max(Math.Min(widest.Name, room - where), name);
		}

		name = Math.Max(Math.Min(name, room - where), MinName);

		return new VariableBudgets(name, where, states);
	}
}
