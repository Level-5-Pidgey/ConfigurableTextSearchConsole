using System.Text.RegularExpressions;
using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public class RegexExtractor : IFieldExtractor
{
	public string Rule { get; set; } = string.Empty;

	public int? Group { get; set; }

	public string? Extract(string source)
	{
		if (string.IsNullOrEmpty(Rule))
		{
			return source;
		}

		var match = Regex.Match(source, Rule);
		if (!match.Success)
		{
			return null;
		}

		if (Group is > 0 && Group <= match.Groups.Count)
		{
			return match.Groups[Group.Value].Value;
		}

		return match.Value;
	}
}

public partial class EmailBodyExtractor : IFieldExtractor
{
	public string? Extract(string source)
	{
		if (string.IsNullOrWhiteSpace(source))
		{
			return null;
		}
		
		// Regex split on the first set of email headers
		var split = BodySplitRegex().Split(source, 2) ;
		if (split.Length < 2)
		{
			return null;
		}
		var body = split.Last();
		
		// Split again on possible "forwarded" dividers
		var bodyParts = ForwardedBodyRegex().Split(body, 2) ;

		return bodyParts.First().Trim();
	}

	[GeneratedRegex(@"(?:\r?\n){2}")]
	private static partial Regex BodySplitRegex();

	[GeneratedRegex(@"(?:-{5,}\s*[Ff]orwarded(?: by)?|-{5,}\s*[Oo]riginal [Mm]essage\s*-{5,})")]
	private static partial Regex ForwardedBodyRegex();
}

public class DirectExtractor : IFieldExtractor
{
	public string? Extract(string source) => source;
}