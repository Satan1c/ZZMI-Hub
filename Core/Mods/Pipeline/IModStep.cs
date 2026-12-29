namespace ZZMI_Hub.Core.Mods.Pipeline;

public interface IModStep
{
	string Name { get; }

	bool NeedsOtherMods => false;

	void Apply(ModContext mod);
}
