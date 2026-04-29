using System.Globalization;
using ConfigurableTextSearchConsole.Config;
using ConfigurableTextSearchConsole.Handlers;
using Lucene.Net.Analysis.En;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Store;
using Lucene.Net.Util;
using Spectre.Console;
using Spectre.Console.Cli;
using DataType = ConfigurableTextSearchConsole.Config.DataType;
using FieldStrategy = ConfigurableTextSearchConsole.Config.FieldStrategy;

namespace ConfigurableTextSearchConsole.Commands;

public class IndexCommand : Command<IndexCommand.Settings>
{
	public class Settings : GlobalSettings
	{
	}

	protected override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
	{
		var configEnv = Environment.GetEnvironmentVariable("CONFIG_FILE_PATH");
		var path = settings.ConfigPath ?? configEnv;

		var config = ConfigLoader.Load(path);

		var luceneDirectory = FSDirectory.Open(new DirectoryInfo(config.IndexMethod.Settings.Path));
		var analyser = new EnglishAnalyzer(LuceneVersion.LUCENE_48);
		var indexConfig = new IndexWriterConfig(LuceneVersion.LUCENE_48, analyser)
		{
			OpenMode = OpenMode.CREATE,
			RAMBufferSizeMB = 128.0
		};

		var count = 0;
		using var writer = new IndexWriter(luceneDirectory, indexConfig);

		var progress = AnsiConsole.Status()
			.Start("Indexing...", ctx =>
			{
				IngestionFactory.LoadRecords(config, record =>
				{
					var doc = new Document();

					foreach (var field in config.Fields)
					{
						var extractedValue = field.Mapping.GetFromSource(record);
						if (string.IsNullOrEmpty(extractedValue))
						{
							return;
						}

						var processedValue = extractedValue.Trim();

						switch (field.DataType)
						{
							case DataType.Text:
								switch (field.FieldStrategy)
								{
									case FieldStrategy.Analyzed:
										doc.Add(new TextField(field.FieldName, processedValue, Field.Store.YES));
										break;
									case null:
									case FieldStrategy.Exact:
										doc.Add(new StringField(field.FieldName, processedValue, Field.Store.YES));
										break;
									default:
										throw new ArgumentOutOfRangeException(nameof(field.FieldStrategy));
								}

								break;

							case DataType.Date:
								var dateLong = ParseDateTicks(processedValue);
								switch (field.FieldStrategy)
								{
									case FieldStrategy.Range:
										doc.Add(new Int64Field(field.FieldName, dateLong, Field.Store.YES));
										break;
									default:
										throw new InvalidOperationException(
											$"Date field '{field.FieldName}' must use Range strategy.");
								}

								break;

							case DataType.Number:
								var numValue = ParseNumber(processedValue);
								switch (field.FieldStrategy)
								{
									case FieldStrategy.Range:
										doc.Add(new Int64Field(field.FieldName, numValue, Field.Store.YES));
										break;
									default:
										throw new InvalidOperationException(
											$"Number field '{field.FieldName}' must use Range strategy.");
								}

								break;
							default:
								throw new ArgumentOutOfRangeException(nameof(field.DataType));
						}
					}

					writer.AddDocument(doc);

					count++;
					ctx.Status = $"Indexed {count} documents...";
				});

				return count;
			});

		writer.Commit();
		AnsiConsole.MarkupLine($"[green]Indexed {count} documents.[/]");

		return 0;
	}

	private static long ParseNumber(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return 0;
		}

		var trimmed = value.Trim();
		return long.TryParse(trimmed, out var result)
			? result
			: 0;
	}

	private static long ParseDateTicks(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return 0;
		}

		var trimmed = value.Trim();
		if (long.TryParse(trimmed, out var result))
		{
			return result;
		}

		return DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)
			? dto.Ticks
			: 0;
	}
}