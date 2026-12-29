namespace ZZMI_Hub.Core.Settings;

public sealed class HubSettings
{
	public const int CurrentSchema = 1;

	public int Schema { get; set; } = CurrentSchema;

	public string? LastPath { get; set; }

	public string? DataPath { get; set; }

	public List<string>? Tools { get; set; }

	public Dictionary<string, string> Options { get; set; } = [];

	public bool DryRun { get; set; }

	public bool Backup { get; set; } = true;

	public bool IncludeDisabled { get; set; }

	public string AssetRepository { get; set; } = "Satan1c/ZZ-Model-Importer-Assets";

	public string LodRepository { get; set; } = "xardas228/LoDs";

	public string? LodClone { get; set; }

	public string? AssetClone { get; set; }

	public WindowSettings Window { get; set; } = new();

	public string? Theme { get; set; }

	public List<string> ThemeOverlays { get; set; } = [];

	public Dictionary<string, List<string>> ThemeOptions { get; set; } = [];

	public string? Language { get; set; }

	public bool ReduceMotion { get; set; }

	public bool CompactValues { get; set; } = true;

	public string? GitHubToken { get; set; }

	public Dictionary<string, string> EditorFolders { get; set; } = [];

	public string AppRepository { get; set; } = ReleaseAssets.DefaultRepository;

	public DataSource DataSource { get; set; } = DataSource.Release;

	public bool CheckForUpdates { get; set; } = true;
}

public sealed class WindowSettings
{
	private const double DefaultWidth = 1180;
	private const double DefaultHeight = 760;
	public const double DefaultPanelWidth = 430;

	public double Width { get; set; } = DefaultWidth;

	public double Height { get; set; } = DefaultHeight;

	public double PanelWidth { get; set; } = DefaultPanelWidth;

	public bool Maximized { get; set; }
}
