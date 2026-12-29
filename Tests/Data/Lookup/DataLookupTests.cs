using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tests.Data.Storage;

namespace ZZMI_Hub.Tests.Data.Lookup;

[Trait("Area", "Data")]
public sealed class DataLookupTests : IDisposable
{
	private readonly StoredData _files = new();

	[Theory]
	[InlineData("a0a00002", "Rhea/Hair Position (v0, 2024-01-15)")]
	[InlineData("A0A00003", "Rhea/Hair Blend (v0, 2024-01-15)")]
	[InlineData("a1a10005", "Rhea/Hair Draw (v1, 2024-05-20)")]
	[InlineData("c2c20003", "Rhea/Hair LoD2 Blend (v1, 2024-05-20)")]
	[InlineData("d0d00002", "Rhea/Hair ALightMap (v0, 2024-01-15)")]
	public void A_hash_is_found_with_its_character_and_version(string hash, string expected) =>
		Assert.Equal([expected], Index().Find(hash).Select(reference => reference.ToString().Replace("Texture ", "", StringComparison.Ordinal)));

	[Fact]
	public void An_unknown_hash_finds_nothing() => Assert.Empty(Index().Find("ffffffff"));

	[Fact]
	public void A_part_without_textures_uses_those_of_part_A()
	{
		var database = _files.Load(StoredData.Full);

		var face = FixerIndex.Component(new FixerIndex(database).Database.Characters[0].Latest(), "Face")!;

		Assert.All(face.Parts, part => Assert.Equal(["d0d00004"], part.Textures.Select(texture => texture.Hash)));
		Assert.Equal(StoredData.Full.TrimEnd(), _files.Json(database));
	}

	[Theory]
	[InlineData("d0d00005")]
	[InlineData(" D0D00005 ")]
	public void The_dhash_of_a_texture_is_found_however_a_mod_writes_its_hash(string hash)
	{
		var rhea = _files.Load(StoredData.Full).Characters[0];

		Assert.Equal(0x1fUL, FixerIndex.Texture(rhea, FixerIndex.Component(rhea.Latest(), "Hair")!, hash)?.Dhash);
	}

	[Fact]
	public void A_texture_hash_the_game_gives_to_different_images_is_known_as_shared()
	{
		var database = _files.Load(StoredData.Full);
		database.Characters[1].Textures["Body"] = new() { ["d0d00001"] = new TextureTraits { Dhash = 1 }, ["d0d00005"] = new TextureTraits { Dhash = 0x1f } };

		var index = new FixerIndex(database);

		Assert.True(index.IsSharedTextureHash("d0d00001"));
		Assert.False(index.IsSharedTextureHash("d0d00005"));
	}

	public void Dispose() => _files.Dispose();

	private FixerIndex Index() => new(_files.Load(StoredData.Full));
}
