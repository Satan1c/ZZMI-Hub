using System.Globalization;

namespace ZZMI_Hub.Core.Mods.Files;

internal readonly record struct Creation(string Installation, FileStamp Stamp);

internal sealed record BackupEntry(string Name, Creation? Creation, FileStamp? Original = null)
{
	private const string Changed = "changed";
	private const string Created = "created";
	private const char FieldSeparator = ' ';
	private const int UnstampedFieldCount = 2;
	private const int ChangedFieldCount = 4;
	private const int CreatedFieldCount = 5;

	public static BackupEntry? Parse(string line) =>
		ParseChanged(line) ?? ParseUnstamped(line) ?? ParseCreated(line);

	public string ToLine() =>
		Creation is var (installation, stamp)
			? string.Join(FieldSeparator, Created, installation, stamp.Length, stamp.Written.Ticks, Name)
			: Original is var (length, written)
				? string.Join(FieldSeparator, Changed, length, written.Ticks, Name)
				: string.Join(FieldSeparator, Changed, Name);

	private static BackupEntry? ParseChanged(string line) =>
		line.Split(FieldSeparator, ChangedFieldCount) is [Changed, var length, var written, var name] && ToStamp(length, written) is { } original
			? new BackupEntry(name, null, original)
			: null;

	private static BackupEntry? ParseUnstamped(string line) =>
		line.Split(FieldSeparator, UnstampedFieldCount) is [Changed, var name] ? new BackupEntry(name, null) : null;

	private static BackupEntry? ParseCreated(string line) =>
		line.Split(FieldSeparator, CreatedFieldCount) is [Created, var installation, var length, var written, var name]
		&& InstallationId.IsWellFormed(installation)
		&& ToStamp(length, written) is { } stamp
			? new BackupEntry(name, new Creation(installation, stamp))
			: null;

	private static FileStamp? ToStamp(string length, string written) =>
		TryParse(length, out var bytes) && TryParse(written, out var ticks) && ticks <= DateTime.MaxValue.Ticks
			? new FileStamp(bytes, new DateTime(ticks, DateTimeKind.Utc))
			: null;

	private static bool TryParse(string number, out long value) => long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
