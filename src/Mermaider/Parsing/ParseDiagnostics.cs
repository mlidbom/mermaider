using System.Globalization;
using System.Text.RegularExpressions;

namespace Mermaider.Parsing;

internal static class ParseDiagnostics
{
	/// <summary>
	/// Parsers see trimmed statements without comments or blank lines, so they cannot know the line number.
	/// Find the offending statement in the original text and add it to the exception.
	/// </summary>
	internal static MermaidParseException Locate(MermaidParseException ex, string originalText)
	{
		var source = ex.SourceLine;
		if (ex.Line is not null || source is null || source.Length == 0)
			return ex;

		var first = source.Split('\n')[0].Trim();
		var lines = originalText.Split('\n');
		for (var i = 0; i < lines.Length; i++)
		{
			if (lines[i].Trim() == first)
				return ex.WithLine(i + 1);
		}
		return ex;
	}

	/// <summary>
	/// Read digits that a pattern matched as an <see cref="int"/>. They may be too many for one, and <c>\d</c> also matches digits that
	/// aren't ASCII: strict refuses those, lenient gets false and skips the statement.
	/// </summary>
	internal static bool TryReadInt(Group digits, string line, string what, bool strict, out int value)
	{
		if (int.TryParse(digits.Value, NumberStyles.None, CultureInfo.InvariantCulture, out value))
			return true;

		if (strict)
			throw new MermaidParseException(
				$"{what} '{digits.Value}' is not a whole number between 0 and {int.MaxValue}",
				line,
				$"a whole number between 0 and {int.MaxValue}",
				column: digits.Index + 1
			);
		return false;
	}
}
