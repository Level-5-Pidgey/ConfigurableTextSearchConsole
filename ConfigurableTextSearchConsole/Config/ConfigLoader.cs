using System.Text.Json;
using System.Text.Json.Serialization;
using ConfigurableTextSearchConsole.Config.Interfaces;
using ConfigurableTextSearchConsole.Config.Validators;

namespace ConfigurableTextSearchConsole.Config;

public static class ConfigLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		Converters = { new JsonStringEnumConverter() }
	};

	public static AppConfig Load(string? filePath)
	{
		if (filePath is null)
		{
			throw new FileNotFoundException("Configuration file path not provided.");
		}

		if (!File.Exists(filePath))
		{
			throw new FileNotFoundException($"Configuration file not found: {filePath}", filePath);
		}

		var json = File.ReadAllText(filePath);
		var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions)
		             ?? throw new JsonException("Failed to deserialize configuration.");

		Validate(config);

		return config;
	}

	private static void CheckFieldUniqueness(int fieldLength, string fieldName, string example)
	{
		switch (fieldLength)
		{
			case 0:
				throw new InvalidOperationException(
					$"At least one field must be marked as the {fieldName} field {example}.");
			case > 1:
				throw new InvalidOperationException(
					$"Only one field can be marked as the {fieldName} field.");
		}
	}
	private static void Validate(AppConfig config)
	{
		ValidateFileSource(config.Source);
		ValidateIndexMethod(config.IndexMethod);

		var defaultFields = config.Fields
			.Where(x => x.IsDefault)
			.ToList();
		CheckFieldUniqueness(defaultFields.Count, "default", "(IsDefault = true)");

		var defaultField = defaultFields.First();
		if (!defaultField.FieldStrategy.HasValue)
		{
			throw new InvalidOperationException(
				"The default field must also be indexed (FieldStrategy must be set).");
		}

		var identifierFields = config.Fields
			.Where(x => x.IsIdentifier)
			.ToList();
		CheckFieldUniqueness(identifierFields.Count, "identifier", "(IsIdentifier = true)");

		IFormatValidator validator = config.Format switch
		{
			CsvDataFormat => new CsvFormatValidator(),
			_ => throw new NotSupportedException($"No validator for {config.Format.GetType().Name}")
		};

		validator.Validate(config.Format, config.Fields);
	}

	private static void ValidateFileSource(IDataSource source)
	{
		if (source is not FileSource fileSource)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(fileSource.Path))
		{
			throw new InvalidOperationException("FileSource path cannot be empty.");
		}

		if (!File.Exists(fileSource.Path))
		{
			throw new FileNotFoundException($"Source file not found: {fileSource.Path}", fileSource.Path);
		}
	}

	private static void ValidateIndexMethod(IndexMethod indexMethod)
	{
		if (string.IsNullOrWhiteSpace(indexMethod.Settings.Path))
		{
			throw new InvalidOperationException("IndexMethod settings path cannot be empty.");
		}

		var directoryPath = indexMethod.Settings.Path;
		var directory = new DirectoryInfo(directoryPath);

		if (directory.Exists)
		{
			return;
		}

		var parent = directory.Parent;
		while (parent != null && !parent.Exists)
			parent = parent.Parent;

		if (parent == null || !parent.Exists)
		{
			throw new DirectoryNotFoundException(
				$"Index path directory does not exist and cannot be created: {directoryPath}");
		}

		Directory.CreateDirectory(directoryPath);
	}
}