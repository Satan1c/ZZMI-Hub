namespace ZZMI_Hub.Data.Generator.Git;

public sealed record GitObject(string Id, string Type, long Size, byte[] Content);
