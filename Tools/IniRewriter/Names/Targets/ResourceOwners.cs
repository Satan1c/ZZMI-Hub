using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.Shared.Identification.Matching;
using ZZMI_Hub.Tools.Shared.Ini.Renames;

namespace ZZMI_Hub.Tools.IniRewriter.Names.Targets;

internal static class ResourceOwners
{
	private sealed record CopySource(OverrideMatch? Match, IniSection? Resource);

	public static Dictionary<IniSection, OverrideMatch> Of(ModContext mod, ModFingerprint fingerprint)
	{
		var owners = IndexBufferOwners(fingerprint);
		var copies = Copies(mod, fingerprint);
		var firstBound = FirstBound(fingerprint);

		foreach (var target in copies.Keys)
		{
			if (CopyOwner(target, copies, owners, firstBound) is { } owner)
				owners.TryAdd(target, owner);
		}

		return owners;
	}

	private static Dictionary<IniSection, OverrideMatch> IndexBufferOwners(ModFingerprint fingerprint)
	{
		var firsts = fingerprint.Overrides
			.Where(m => m.Ref.Kind == HashKind.Ib)
			.Select(m => (Match: m, Ib: m.Override.InSlot("ib").FirstOrDefault(b => b.Resource is not null)?.Resource))
			.Where(x => x.Ib is not null)
			.GroupBy(x => x.Ib!.Section);

		var owners = new Dictionary<IniSection, OverrideMatch>();
		foreach (var group in firsts)
		{
			if (Single(group.Select(x => x.Match)) is { } owner)
				owners[group.Key] = owner;
		}

		return owners;
	}

	private static Dictionary<IniSection, List<CopySource>> Copies(ModContext mod, ModFingerprint fingerprint)
	{
		var copies = new Dictionary<IniSection, List<CopySource>>();

		foreach (var match in fingerprint.Overrides)
		{
			foreach (var entry in match.Override.Entries)
				AddCopy(copies, mod, match, entry.Entry);
		}

		return copies;
	}

	private static void AddCopy(
		Dictionary<IniSection, List<CopySource>> copies,
		ModContext mod,
		OverrideMatch match,
		IniEntry entry)
	{
		if (CopyOperands.Parse(entry.ValueCode) is not { IsReference: false } copy)
			return;

		if (mod.Analysis.ResourceNamed(ModAnalysis.ResourceName(entry.Key)) is not { } target)
			return;

		var from = BindingRoles.Buffer(copy.Source) is not null
			? new CopySource(match, null)
			: SourceResource(mod, copy.Source);
		if (from is null)
			return;

		copies.ListFor(target.Section).Add(from);
	}

	private static CopySource? SourceResource(ModContext mod, string name) =>
		mod.Analysis.ResourceNamed(name) is { } source ? new CopySource(null, source.Section) : null;

	private static OverrideMatch? CopyOwner(
		IniSection target,
		Dictionary<IniSection, List<CopySource>> copies,
		Dictionary<IniSection, OverrideMatch> owners,
		Dictionary<IniSection, OverrideMatch> firstBound)
	{
		var visiting = new HashSet<IniSection>();
		var search = new OwnerSearch(target);
		DepthFirst.Run(search, Resolve);

		return search.Owner;

		IEnumerable<OwnerSearch> Resolve(OwnerSearch search)
		{
			search.Owner = owners.GetValueOrDefault(search.Resource);
			if (search.Owner is not null || !copies.TryGetValue(search.Resource, out var sources) || !visiting.Add(search.Resource))
				yield break;

			var found = new List<OverrideMatch?>();
			foreach (var source in sources)
			{
				if (source.Resource is not { } resource)
				{
					found.Add(source.Match);
					continue;
				}

				var inner = new OwnerSearch(resource);
				yield return inner;
				found.Add(inner.Owner ?? firstBound.GetValueOrDefault(resource));
			}

			visiting.Remove(search.Resource);
			search.Owner = found.All(o => o is not null) ? Single(found.OfType<OverrideMatch>()) : null;
		}
	}

	private sealed class OwnerSearch(IniSection resource)
	{
		public IniSection Resource => resource;

		public OverrideMatch? Owner { get; set; }
	}

	private static Dictionary<IniSection, OverrideMatch> FirstBound(ModFingerprint fingerprint)
	{
		var first = new Dictionary<IniSection, OverrideMatch>();

		foreach (var match in fingerprint.Overrides)
		{
			foreach (var binding in match.Override.Bindings.Where(b => b.Resource is not null))
				first.TryAdd(binding.Resource!.Section, match);
		}

		return first;
	}

	private static OverrideMatch? Single(IEnumerable<OverrideMatch> matches)
	{
		var list = matches.ToList();
		var owners = list.Select(m => (m.Component, Part: OverrideNames.Part(m))).Distinct().ToList();

		return owners.Count == 1 ? list[0] : null;
	}
}
