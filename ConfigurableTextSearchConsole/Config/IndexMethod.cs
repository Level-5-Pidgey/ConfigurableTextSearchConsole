namespace ConfigurableTextSearchConsole.Config;

public class IndexMethod
{
	public string Name { get; set; } = string.Empty;

	public required IndexSettings Settings { get; set; }
}

public class IndexSettings
{
	public required string Path { get; set; }
}