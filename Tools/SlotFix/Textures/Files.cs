using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Textures.Dds;
using ZZMI_Hub.Core.Textures.Slots;

namespace ZZMI_Hub.Tools.SlotFix.Textures;

internal sealed class TextureFiles(ModContext mod)
{
	private const int HeadBytes = 148;

	public string? PathOf(string resource) =>
		mod.NamespaceAnalysis.ResourceNamed(resource)?.FullPath;

	public bool Has(string resource) => PathOf(resource) is { } path && mod.Files.Exists(path);

	public TextureLook? Look(string resource) => Reading(resource, stream =>
		Header(stream) is { } header && TextureFeatures.Of(header, stream) is { } features ? new TextureLook(header, features) : null);

	public TextureFeatures? Sample(string resource, DdsHeader header, int maxSize) =>
		Reading(resource, stream => TextureFeatures.Of(header, stream, maxSize));

	public T? Reading<T>(string resource, Func<Stream, T?> read)
	{
		if (PathOf(resource) is not { } path)
			return default;

		try
		{
			if (!mod.Files.Exists(path))
				return default;

			using Stream stream = mod.Files.Staged.Contains(path)
				? new MemoryStream(mod.Files.Read(path), writable: false)
				: new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

			return read(stream);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			ReportUnreadable(path, e);
			return default;
		}
	}

	public static DdsHeader? Header(Stream stream)
	{
		var head = new byte[HeadBytes];

		return DdsHeader.Parse(head.AsSpan(0, stream.ReadAtLeast(head, HeadBytes, throwOnEndOfStream: false)));
	}

	private void ReportUnreadable(string path, Exception exception)
	{
		var message = Message.Of(MessageCode.CouldNotRead, Path.GetRelativePath(mod.Directory, path)).Because(Message.From(exception));

		mod.Report.AddMissing(new ReportEntry(ReportLevel.Warning, ToolIds.SlotFix, message));
	}
}
