using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Files;

namespace ZZMI_Hub.Core.Mods.Analysis;

public sealed class ResourceInfo(IniSection section, string directory, ModFiles files)
{
	private (string File, string Path)? _resolved;

	public IniSection Section { get; } = section;

	public string Name => Section.Name;

	public int? Stride => Section.IntValue("stride");

	public string? Format => Section.Value("format");

	public string? FileName => Section.Value("filename");

	public string? FullPath
	{
		get
		{
			if (FileName is not { } file)
				return null;

			if (_resolved?.File != file)
				_resolved = (file, files.Resolve(file, directory));

			return _resolved?.Path;
		}
	}

	public override string ToString() => $"[{Name}] {FileName}";
}
