using ZZMI_Hub.Core.Settings;
using ZZMI_Hub.Data.FixerData;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Data.Generator;
using ZZMI_Hub.Gui.ViewModels.Data;
using ZZMI_Hub.Host;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Gui.Support;

internal sealed class DataPanel : IDisposable
{
	private readonly TempFolder _folder = new();

	public DataPanel() => Model = new FixerDataViewModel(Picker)
	{
		OutputPath = PathOf(FixerDataStore.DefaultFileName),
		GitHub = new AssetSource.GitHub(HostedRepository.Name, PathOf("clones"), Assets.Host),
		Lods = null,
		Cache = new RepositoryCacheViewModel { Folder = PathOf("clones") },
		Release = new ReleaseFixerData(GitHub.Client, keys: SigningKey.Known),
	};

	public FixerDataViewModel Model { get; }

	public FakePicker Picker { get; } = new();

	public FakeGitHub GitHub { get; } = new();

	public HostedRepository Assets { get; } = new();

	public string PathOf(string name) => Path.Combine(_folder.Path, name);

	public void PublishData()
	{
		var data = File.ReadAllBytes(WriteData("asset.bin"));

		GitHub.PublishSigned(new HubSettings().AppRepository, "1.0.0", (FixerDataStore.DefaultFileName, data));
	}

	public string WriteData(string name)
	{
		var path = PathOf(name);
		new FixerDatabase { Characters = [new CharacterHistory { Name = "Nova", Versions = [] }] }.Save(path);
		return path;
	}

	public void CommitCharacter() => Assets.Commit(("PlayerCharacterData/Nova/hash.json", """
		[{
			"component_name": "Body", "root_vs": "", "draw_vb": "", "position_vb": "", "blend_vb": "", "texcoord_vb": "",
			"ib": "1234abcd", "object_indexes": [0]
		}]
		"""));

	public string? Row(string label) => Model.Rows.SingleOrDefault(r => r.Label == label)?.Value;

	public void Dispose()
	{
		GitHub.Dispose();
		Assets.Dispose();
		_folder.Dispose();
	}
}
