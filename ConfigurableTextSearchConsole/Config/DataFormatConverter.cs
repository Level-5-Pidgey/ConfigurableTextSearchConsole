using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public class CsvDataFormat : IDataFormat
{
	public bool HasHeaders { get; init; } = true;
	public List<ColumnMapping> ColumnMappings { get; set; } = new();
}

public class FileSource : IDataSource
{
	public string Path { get; init; }

	public FileSource(string path)
	{
		Path = path;
	}

	public Stream OpenStream()
	{
		if (File.GetAttributes(Path).HasFlag(FileAttributes.Directory))
		{
			throw new InvalidOperationException($"{nameof(FileSource)} does not handle reading directories. " +
			                                    $"Please point to a single file.");
		}

		return File.OpenRead(Path);
	}
}