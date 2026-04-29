using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public class CsvFieldMapping : IFieldMapping
{
	public string SourceColumn { get; set; } = string.Empty;
	public required IFieldExtractor Extractor { get; set; }
	public ITransform? Transform { get; set; }

	public string? GetFromSource(Dictionary<string, string> record)
	{
		if (!record.TryGetValue(SourceColumn, out var sourceValue) || string.IsNullOrEmpty(sourceValue))
		{
			return null;
		}

		var extracted = Extractor.Extract(sourceValue)?.Trim();
		return Transform?.Apply(extracted) ?? extracted;
	}
}