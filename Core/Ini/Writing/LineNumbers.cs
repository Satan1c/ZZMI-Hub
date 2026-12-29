using ZZMI_Hub.Core.Ini.Syntax;

namespace ZZMI_Hub.Core.Ini.Writing;

internal sealed class LineNumbers
{
	private int _last;
	private bool _lastIsBlank;

	public static void Update(IniDocument document)
	{
		var numbers = new LineNumbers();
		numbers.Number(document.Preamble);

		IniSection? previous = null;
		foreach (var section in document.Sections)
		{
			numbers.Number(section, previous);
			previous = section;
		}

		numbers.Number(document.Epilogue);
	}

	private void Number(IniSection section, IniSection? previous)
	{
		if (IniWriter.Separated(section, previous) && _last > 0 && !_lastIsBlank)
			Next();

		Number(section.LeadingComments);
		section.Line = Next();
		Number(section.Body);
	}

	private void Number(IReadOnlyList<IniNode> nodes)
	{
		foreach (var node in nodes)
		{
			if (node is IniConditional block)
				Number(block);
			else
				node.Line = Next(blank: node is IniBlank);
		}
	}

	private void Number(IniConditional block)
	{
		block.Line = _last + 1;

		foreach (var branch in block.Branches)
		{
			branch.Line = Next();
			Number(branch.Body);
		}

		Next();
	}

	private int Next(bool blank = false)
	{
		_lastIsBlank = blank;
		return ++_last;
	}
}
