using System.Buffers;
using System.Security.Cryptography;
using ZZMI_Hub.Core.Files;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Core.Mods.Files;

internal sealed record InstallationId(string Value, Message? Failure)
{
	private const int Length = 32;
	private static readonly string Unstored = New();
	private static readonly SearchValues<char> LowerHexDigits = SearchValues.Create("0123456789abcdef");

	public static InstallationId Load()
	{
		var path = AppFolders.InstallationId;
		try
		{
			return new InstallationId(Read(path) ?? Create(path), Failure: null);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return new InstallationId(Unstored, Message.Of(MessageCode.CouldNotWrite, path).Because(Message.From(exception)));
		}
	}

	public static Message? FailureOf(Lazy<InstallationId> installation) => installation.IsValueCreated ? installation.Value.Failure : null;

	public static bool IsWellFormed(string id) => id.Length == Length && !id.AsSpan().ContainsAnyExcept(LowerHexDigits);

	private static string New() => RandomNumberGenerator.GetHexString(Length, lowercase: true);

	private static string? Read(string path)
	{
		if (!File.Exists(path))
			return null;

		var stored = File.ReadAllText(path).Trim();

		return IsWellFormed(stored) ? stored : null;
	}

	private static string Create(string path)
	{
		if (File.Exists(path) && Read(path) is null)
			File.Delete(path);

		var temporary = AtomicFile.Stage(path, staged => File.WriteAllText(staged, New()));
		try
		{
			Publish(temporary, path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && Read(path) is not null)
		{
			// Ignored: another process has stored its id first, and both use that one.
		}
		finally
		{
			AtomicFile.Discard(temporary);
		}

		return Read(path) ?? throw new IOException($"{path} holds no id.");
	}

	private static void Publish(string temporary, string path)
	{
		try
		{
			// On Unix, File.Move can replace a file that appears after its check, but a hard link never does.
			HardLink.Create(path, temporary);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && Read(path) is null)
		{
			// Some file systems, such as exFAT, have no hard links.
			File.Move(temporary, path, overwrite: false);
		}
	}
}
