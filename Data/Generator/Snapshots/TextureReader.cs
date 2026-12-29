using ZZMI_Hub.Data.FixerData.Dumps;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator.Git;

namespace ZZMI_Hub.Data.Generator.Snapshots;

internal sealed class TextureReader(GitRepository git, IProgress<string>? progress = null)
{
	private const int HashDigits = 8;

	private readonly TextureTable _table = new();
	private readonly WarningLog _warnings = new(progress);

	public Dictionary<string, Dictionary<string, TextureTraits>> Textures() => _table.ToModel();

	public void Add(CharacterFolder folder, CommitInfo commit)
	{
		var json = git.Show(commit.Sha, $"{folder.PathAt(git, commit.Sha)}/hash.json")!;
		if (HashJson.ReadTextures(json, problem => _warnings.Add($"{folder.Name} {problem}; skipped")) is not { } textures)
		{
			_warnings.Add($"{folder.Name}: the textures in its hash.json at {commit.Sha[..7]} cannot be read; skipped");
			return;
		}

		foreach (var texture in textures)
			Add(folder.Name, texture);
	}

	private void Add(string character, DumpTexture texture)
	{
		if (texture.Hash.Length != HashDigits || !texture.Hash.All(char.IsAsciiHexDigit))
		{
			_warnings.Add($"{character}: texture hash \"{texture.Hash}\" is not {HashDigits} hex digits; skipped");
			return;
		}

		var traits = new TextureTraits { Dhash = Dhash(character, texture), Format = texture.Format };
		if (traits is not { Dhash: null, Format: null })
			_table.Add(texture.Component, texture.Hash.ToLowerInvariant(), traits);
	}

	private ulong? Dhash(string character, DumpTexture texture)
	{
		if (texture.Dhash is null)
			return null;

		if (DhashText.TryParse(texture.Dhash, out var dhash))
			return dhash;

		_warnings.Add($"{character} texture {texture.Hash}: dhash \"{texture.Dhash}\" is not 1 to 16 hex digits; skipped");
		return null;
	}
}
