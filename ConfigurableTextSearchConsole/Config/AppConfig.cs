using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public class AppConfig
{
	public required IDataSource Source { get; init; }

	public required IDataFormat Format { get; init; }

	public required List<FieldDefinition> Fields { get; init; }

	public required IndexMethod IndexMethod { get; init; }

	public required ReturnInfo ReturnInfo { get; init; }
}