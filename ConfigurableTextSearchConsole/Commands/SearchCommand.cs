using System.Globalization;
using ConfigurableTextSearchConsole.Config;
using Lucene.Net.Analysis;
using Lucene.Net.Analysis.En;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Lucene.Net.Util;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ConfigurableTextSearchConsole.Commands;

public class SearchCommand : Command<SearchCommand.Settings>
{
	public class Settings : GlobalSettings
	{
		[CommandArgument(0, "[query]")] public string[]? Query { get; set; }
	}

	// TODO make this configurable
	private const int PageSize = 10;

	protected override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
	{
		var configEnv = Environment.GetEnvironmentVariable("CONFIG_FILE_PATH");
		var path = settings.ConfigPath ?? configEnv;

		var config = ConfigLoader.Load(path);

		var returnField = config.Fields
			.FirstOrDefault(x => x.IsDefault);
		if (returnField is null)
		{
			AnsiConsole.MarkupLine($"[red]No field found for {path}[/]");
			return -1;
		}

		var identifierField = config.Fields.First(x => x.IsIdentifier);

		var luceneDirectory = FSDirectory.Open(new DirectoryInfo(config.IndexMethod.Settings.Path));

		if (!DirectoryReader.IndexExists(luceneDirectory))
		{
			AnsiConsole.MarkupLine("[red]Lucene Index Not Found[/]");
			return -1;
		}

		using var reader = DirectoryReader.Open(luceneDirectory);
		var searcher = new IndexSearcher(reader);
		var analyser = new EnglishAnalyzer(LuceneVersion.LUCENE_48);

		var queryText = settings.Query is { Length: > 0 } ? string.Join(" ", settings.Query) : null;

		// Fixed single search (if provided via command arguments)
		if (!string.IsNullOrWhiteSpace(queryText))
		{
			var parser = new QueryParser(LuceneVersion.LUCENE_48, returnField.FieldName, analyser)
			{
				DefaultOperator = Operator.AND
			};
			var query = parser.Parse(queryText);
			var totalCount = 0;

			// TODO ideally we'd use the same pagination return style here and auto-accept the "next page" prompt but that would require a bunch of re-jigging
			//		for now I am just returning the first page of results to the user
			var (results, _, _) = PerformSearch(searcher, query, analyser, config, identifierField, null, PageSize);
			if (results.Count == 0)
			{
				AnsiConsole.MarkupLine("No results found");
			}
			else
			{
				DisplayResults(results, returnField, identifierField, ref totalCount);
			}

			return 0;
		}

		// Interactive search
		return PerformInteractiveSearch(returnField, analyser, searcher, config, identifierField);
	}

	private static int PerformInteractiveSearch(FieldDefinition returnField, EnglishAnalyzer analyser,
		IndexSearcher searcher, AppConfig config, FieldDefinition identifierField)
	{
		while (true)
		{
			AnsiConsole.Clear();

			var prompt = new TextPrompt<string>("Search Query:")
				.PromptStyle(new Style(Color.Red))
				.DefaultValueStyle(new Style(Color.Red))
				.AllowEmpty();

			var searchQuery = AnsiConsole.Prompt(prompt).Trim();
			if (searchQuery.Length == 0)
			{
				AnsiConsole.Clear();
				continue;
			}

			var parser = new QueryParser(LuceneVersion.LUCENE_48, returnField.FieldName, analyser)
			{
				DefaultOperator = Operator.AND
			};
			var query = parser.Parse(searchQuery);

			ScoreDoc? pointer = null;
			var hasMore = true;
			var totalCount = 0;

			while (hasMore)
			{
				AnsiConsole.Clear();
				var results = new List<SearchResult>();

				AnsiConsole
					.Status()
					.Start("Searching for " + searchQuery + (totalCount > 0 ? $" (Page {totalCount / PageSize + 1})" : ""), ctx =>
					{
						var searchResult = PerformSearch(searcher, query, analyser, config, identifierField, pointer, PageSize);
						results = searchResult.Results;
						pointer = searchResult.LastPointer;
						hasMore = searchResult.HasMore;
					});

				if (results.Count == 0)
				{
					if (totalCount == 0)
					{
						AnsiConsole.MarkupLine("No results found");
						Console.ReadKey(true);
					}
					else
					{
						AnsiConsole.MarkupLine("[bold green]--- End of Results ---[/]");
						Console.ReadKey(true);
					}
					break;
				}

				DisplayResults(results, returnField, identifierField, ref totalCount);

				if (hasMore)
				{
					var choice = AnsiConsole.Prompt(
						new SelectionPrompt<string>()
							.Title("Show more results?")
							.AddChoices("Next Page", "Search Again", "Exit"));

					if (choice == "Search Again")
					{
						break;
					}
					if (choice == "Exit")
					{
						return 0;
					}
				}
				else
				{
					AnsiConsole.MarkupLine("[bold green]--- End of Results ---[/]");
					AnsiConsole.MarkupLine("[grey]Press any key to search again...[/]");
					Console.ReadKey(true);
				}
			}
		}
	}

	private static (List<SearchResult> Results, ScoreDoc? LastPointer, bool HasMore) PerformSearch(
		IndexSearcher searcher,
		Query query,
		Analyzer analyser,
		AppConfig config,
		FieldDefinition identifierField,
		ScoreDoc? pointer,
		int pageSize)
	{
		var docs = pointer is null
			? searcher.Search(query, pageSize)
			: searcher.SearchAfter(pointer, query, pageSize);

		var hasMore = docs.ScoreDocs.Length == pageSize;
		var lastPointer = docs.ScoreDocs.LastOrDefault();

		var results = docs.ScoreDocs
			.Select(x => new SearchResult() { Original = searcher.Doc(x.Doc) })
			.ToList();

		foreach (var rule in config.ReturnInfo.RelatedDocumentRules)
		{
			var definition = config.Fields.FirstOrDefault(f => f.FieldName == rule.FieldName);
			if (definition is null)
			{
				continue;
			}
			
			var bulkQuery = new BooleanQuery();
			var queryCount = 0;
			foreach (var result in results)
			{
				var relatedQuery = CreateRelatedQuery(definition, result.Original, analyser);
				if (relatedQuery == null)
				{
					continue;
				}

				queryCount++;
				bulkQuery.Add(relatedQuery, Occur.SHOULD);
			}

			if (queryCount == 0)
			{
				continue;
			}

			var related = searcher.Search(bulkQuery, pageSize * config.ReturnInfo.MaxRelatedDocuments);
			var candidates = related.ScoreDocs
				.Select(x => searcher.Doc(x.Doc))
				.ToList();

			foreach (var result in results)
			{
				var resultIdentifier = result.Original.Get(identifierField.FieldName);
				var relatedMatches = candidates
					.Where(candidate =>
					{
						if (candidate.Get(identifierField.FieldName) == resultIdentifier)
						{
							return false;
						}

						var candidateValue = candidate.Get(rule.FieldName);
						var originalValue = result.Original.Get(rule.FieldName);

						if (string.IsNullOrWhiteSpace(candidateValue) || string.IsNullOrWhiteSpace(originalValue))
						{
							return false;
						}

						switch (definition.DataType)
						{
							case DataType.Date:
								if (long.TryParse(candidateValue, out var cNum) &&
								    long.TryParse(originalValue, out var oNum))
								{
									var delta = TimeSpan.FromHours(2);
									return Math.Abs(cNum - oNum) <= delta.Ticks;
								}

								return false;
							case DataType.Number:
								if (long.TryParse(candidateValue, out var cDate) &&
								    long.TryParse(originalValue, out var oDate))
								{
									const int delta = 10;
									return Math.Abs(cDate - oDate) <= delta;
								}

								return false;
							case DataType.Text:
								if (definition.FieldStrategy != FieldStrategy.Analyzed)
								{
									return candidateValue == originalValue;
								}

								// I will trust Lucene to return related analyzed text here, but worth evaluating further
								return true;
						}

						return false;
					})
					.Take(config.ReturnInfo.MaxRelatedDocuments)
					.ToArray();

				if (relatedMatches.Length > 0)
				{
					result.RelatedByRule[rule.FieldName] = relatedMatches;
				}
			}
		}

		return (results, lastPointer, hasMore);
	}

	private static void DisplayResults(
		IEnumerable<SearchResult> results,
		FieldDefinition returnField,
		FieldDefinition identifierField,
		ref int totalCount)
	{
		foreach (var result in results)
		{
			totalCount++;
			var mainValue = result.Original.Get(returnField.FieldName);
			if (string.IsNullOrEmpty(mainValue))
			{
				continue;
			}

			var idValue = result.Original.Get(identifierField.FieldName);
			var tree = new Tree($"[blue]{identifierField.FieldName}: {Markup.Escape(idValue ?? "N/A")}[/]");
			tree.AddNode($"[Gray100]{Markup.Escape(mainValue)}[/]");

			foreach (var relatedGroup in result.RelatedByRule)
			{
				var ruleNode = tree.AddNode($"[yellow]Related by {relatedGroup.Key}[/]");
				foreach (var relatedDoc in relatedGroup.Value)
				{
					var relValue = relatedDoc.Get(returnField.FieldName);
					if (string.IsNullOrEmpty(relValue))
					{
						continue;
					}

					var relIdValue = relatedDoc.Get(identifierField.FieldName);
					var truncatedValue = relValue.Length > 100 ? relValue[..97] + "..." : relValue;
					truncatedValue = truncatedValue.Replace("\r", "").Replace("\n", " ");

					ruleNode.AddNode($"[blue]{identifierField.FieldName}: {Markup.Escape(relIdValue ?? "N/A")}[/] - [grey]{Markup.Escape(truncatedValue)}[/]");
				}
			}

			AnsiConsole.Write(tree);
			AnsiConsole.WriteLine();
		}
	}

	private static Query? CreateRelatedQuery(FieldDefinition field, Document original, Analyzer analyzer)
	{
		var value = original.Get(field.FieldName);
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}

		switch (field.DataType)
		{
			case DataType.Text:
				if (field.FieldStrategy != FieldStrategy.Analyzed)
				{
					return new TermQuery(new Term(field.FieldName, value));
				}

				var parser = new QueryParser(LuceneVersion.LUCENE_48, field.FieldName, analyzer);
				return parser.Parse(QueryParserBase.Escape(value));

			case DataType.Date:
				if (!long.TryParse(value, out var dateValue))
				{
					if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
					{
						dateValue = dto.Ticks;
					}
					else
					{
						return null;
					}
				}

				var delta = TimeSpan.FromHours(2).Ticks;
				// TODO This is just a 2h (+/-) detla for now but should expand with configurable RelatedDocumentRules
				return NumericRangeQuery.NewInt64Range(field.FieldName, dateValue - delta, dateValue + delta, true,
					true);

			case DataType.Number:
				if (!long.TryParse(value, out var numValue))
				{
					return null;
				}

				// TODO make this customisable
				long numDelta = 10;
				return NumericRangeQuery.NewInt64Range(field.FieldName, numValue - numDelta, numValue + numDelta, true,
					true);

			default:
				return null;
		}
	}
}

public class SearchResult
{
	public required Document Original { get; set; }
	public Dictionary<string, ICollection<Document>> RelatedByRule { get; set; } = new();
}