using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public enum DataType
{
	Text,
	Date,
	Number
}

public enum FieldStrategy
{
	Analyzed,
	Exact,
	Range
}

public class FieldDefinition
{
	public required string FieldName { get; set; }

	public DataType DataType { get; set; }

	public FieldStrategy? FieldStrategy { get; set; }

	public bool IsDefault { get; set; }

	public bool IsIdentifier { get; set; }

	public required IFieldMapping Mapping { get; set; }
}