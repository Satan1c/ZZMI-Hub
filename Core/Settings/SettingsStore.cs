using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Serialization;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Settings;

public sealed class SettingsStore(string path)
{
	public static SettingsStore Default => new(AppFolders.Settings);

	private const int WriteBufferBytes = 4096;
	private const int ReadAttempts = 3;
	private const int ReadRetryDelayMilliseconds = 50;

	public string Path { get; } = path;

	public HubSettings Load()
	{
		if (!File.Exists(Path))
			return new HubSettings();
		if (Read() is { } settings)
			return settings;

		File.Move(Path, Path + ".bad", overwrite: true);
		return new HubSettings();
	}

	public HubSettings? Read()
	{
		if (!File.Exists(Path))
			return null;

		var text = ReadText();
		try
		{
			return JsonSerializer.Deserialize(text, SettingsJson.Default.HubSettings) ?? new HubSettings();
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static bool IsReadFailure(Exception exception) => exception is IOException or UnauthorizedAccessException;

	public Message UnreadableMessage(Exception exception) => Message.Of(MessageCode.SettingsUnreadable, Path, exception.Message);

	private string ReadText()
	{
		for (var attempt = 1; ; attempt++)
		{
			try
			{
				return File.ReadAllText(Path);
			}
			catch (Exception exception) when (IsReadFailure(exception) && attempt < ReadAttempts)
			{
				Thread.Sleep(ReadRetryDelayMilliseconds);
			}
		}
	}

	public void Save(HubSettings settings)
	{
		Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
		var json = JsonSerializer.Serialize(settings, SettingsJson.Default.HubSettings);

		AtomicFile.Write(Path, temporary =>
		{
			if (settings.GitHubToken is { Length: > 0 })
				WriteOwnerOnly(temporary, json);
			else
				File.WriteAllText(temporary, json);
		});
	}

	private static void WriteOwnerOnly(string file, string text)
	{
		// Access rights are set only when a file is created, so an existing file has to go first.
		File.Delete(file);
		using var stream = OperatingSystem.IsWindows() ? CreateCurrentUserOnly(file) : CreateUnixOwnerOnly(file);
		stream.Write(System.Text.Encoding.UTF8.GetBytes(text));
	}

	[UnsupportedOSPlatform("windows")]
	private static FileStream CreateUnixOwnerOnly(string file) =>
		new(file, new FileStreamOptions
		{
			Mode = FileMode.CreateNew,
			Access = FileAccess.Write,
			UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
		});

	[ExcludeFromCodeCoverage]
	[SupportedOSPlatform("windows")]
	private static FileStream CreateCurrentUserOnly(string file)
	{
		var user = WindowsIdentity.GetCurrent().User
			?? throw new InvalidOperationException("The current Windows user has no security identifier.");
		var security = new FileSecurity();
		security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
		security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));

		return new FileInfo(file).Create(
			FileMode.CreateNew, FileSystemRights.Write, FileShare.None, WriteBufferBytes, FileOptions.None, security);
	}
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(HubSettings))]
internal sealed partial class SettingsJson : JsonSerializerContext;
