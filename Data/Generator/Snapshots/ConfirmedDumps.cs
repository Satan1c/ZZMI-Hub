namespace ZZMI_Hub.Data.Generator.Snapshots;

internal static class ConfirmedDumps
{
	private static readonly (string Character, string Component, string Position)[] Changes =
	[
		("BelleSunlight", "Body", "8a4e97cd"),
		("WiseCrane", "Body", "a388eb6b"),
	];

	public static bool Contains(string character, string component, string position) =>
		Changes.Any(c => c.Character == character && c.Component == component && c.Position.Equals(position, StringComparison.OrdinalIgnoreCase));
}
