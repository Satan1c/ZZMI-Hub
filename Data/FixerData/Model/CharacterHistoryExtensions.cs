namespace ZZMI_Hub.Data.FixerData.Model;

public static class CharacterHistoryExtensions
{
	public static CharacterVersion Latest(this CharacterHistory character) => character.Versions[^1];
}
