using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Data.FixerData.Lookup;

public enum HashKind
{
	Ib,
	Position,
	Blend,
	Texcoord,
	Draw,
	Texture,
}

public sealed record HashRef(
	CharacterHistory Character,
	CharacterVersion Version,
	ComponentSnapshot Component,
	string Owner,
	HashKind Kind,
	PartSnapshot? Part = null,
	TextureSlot? Texture = null,
	int? Lod = null)
{
	public override string ToString() =>
		$"{Owner}{(Lod is null ? "" : $" LoD{Lod}")} {Kind}{(Texture is null ? "" : $" {Part?.Class}{Texture.Slot}")} (v{Version.Index}, {Version.Date:yyyy-MM-dd})";
}
