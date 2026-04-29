namespace ConfigurableTextSearchConsole.Config.Validators;

public class CsvFormatValidator : FormatValidatorBase<CsvDataFormat>
{
	protected override void InnerValidate(IEnumerable<FieldDefinition> fields)
	{
		foreach (var field in fields)
		{
			if (field.Mapping is not CsvFieldMapping csvMapping)
			{
				throw new InvalidOperationException($"Field '{field.FieldName}' must use a {nameof(CsvFieldMapping)}.");
			}

			if (string.IsNullOrWhiteSpace(csvMapping.SourceColumn))
			{
				throw new InvalidOperationException($"Field '{field.FieldName}' is missing a {nameof(CsvFieldMapping.SourceColumn)}.");
			}
		}
	}
}