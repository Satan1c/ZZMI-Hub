namespace ZZMI_Hub.Tools.IniRewriter;

public static class ListDictionaryExtensions
{
	public static List<TValue> ListFor<TKey, TValue>(this Dictionary<TKey, List<TValue>> lists, TKey key)
		where TKey : notnull
	{
		if (!lists.TryGetValue(key, out var list))
			lists[key] = list = [];

		return list;
	}
}
