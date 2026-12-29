using System.Text;

namespace ZZMI_Hub.Data.Generator.Git;

internal sealed class TreeListing
{
	public static readonly TreeListing Empty = new([], [], 0, []);

	private readonly string[] _names;
	private readonly int[] _idAt;
	private readonly int _idLength;
	private readonly byte[] _tree;

	private TreeListing(string[] names, int[] idAt, int idLength, byte[] tree)
	{
		_names = names;
		_idAt = idAt;
		_idLength = idLength;
		_tree = tree;
	}

	public static TreeListing Parse(byte[] tree, int idLength)
	{
		var names = new List<string>();
		var idAt = new List<int>();

		for (var at = 0; at < tree.Length;)
		{
			var space = Array.IndexOf(tree, (byte)' ', at);
			var end = Array.IndexOf(tree, (byte)0, space);
			names.Add(Encoding.UTF8.GetString(tree, space + 1, end - space - 1));
			idAt.Add(end + 1);
			at = end + 1 + idLength;
		}

		return new TreeListing([.. names], [.. idAt], idLength, tree);
	}

	public List<string> Paths(string directory) => [.. _names.Select(name => directory + "/" + name)];

	public string? IdOf(string name) =>
		Array.IndexOf(_names, name) is var entry and >= 0
			? Convert.ToHexStringLower(_tree.AsSpan(_idAt[entry], _idLength))
			: null;
}
