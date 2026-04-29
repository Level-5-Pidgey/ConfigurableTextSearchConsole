using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ConfigurableTextSearchConsole.Config;
using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Handlers;

public static class IngestionFactory
{
	public interface IDataParser
	{
		IEnumerable<Dictionary<string, string>> ParseRecords(Stream stream);

		ISet<string> FieldNames { get; }
	}

	public class CsvDataParser(CsvDataFormat format) : IDataParser
	{
		public IEnumerable<Dictionary<string, string>> ParseRecords(Stream stream)
		{
			if (!stream.CanRead)
			{
				throw new InvalidOperationException("Stream is not readable.");
			}

			using var streamReader = new StreamReader(stream, leaveOpen: true);
			var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
			{
				HasHeaderRecord = format.HasHeaders,
				TrimOptions = TrimOptions.Trim
			};

			using var csvReader = new CsvReader(streamReader, csvConfig);
			if (!csvReader.Read() || !csvReader.ReadHeader())
			{
				yield break;
			}

			var headers = csvReader.HeaderRecord ?? [];
			while (csvReader.Read())
			{
				var record = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (var header in headers)
				{
					if (!FieldNames.Contains(header))
					{
						continue;
					}

					record[header] = csvReader.GetField(header) ?? string.Empty;
				}

				yield return record;
			}
		}

		public ISet<string> FieldNames { get; } = format.ColumnMappings
			.OrderBy(x => x.Ordinal)
			.Select(x => x.FieldName)
			.ToHashSet();
	}

	public interface IParserFactory
	{
		IDataParser GetParser(IDataFormat dataFormat);
	}

	public class ParserFactory : IParserFactory
	{
		public IDataParser GetParser(IDataFormat dataFormat)
		{
			return dataFormat switch
			{
				CsvDataFormat format => new CsvDataParser(format),
				_ => throw new NotSupportedException($"No parser found for {dataFormat.GetType().Name}.")
			};
		}
	}

	public static void LoadRecords(AppConfig config, Action<Dictionary<string, string>> onRecord)
	{
		var parserFactory = new ParserFactory();
		var parser = parserFactory.GetParser(config.Format);

		using var stream = config.Source.OpenStream();
		foreach (var record in parser.ParseRecords(stream)) onRecord(record);
	}
}