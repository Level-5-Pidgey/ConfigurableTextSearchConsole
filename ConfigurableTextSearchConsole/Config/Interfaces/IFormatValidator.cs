namespace ConfigurableTextSearchConsole.Config.Interfaces;

public interface IFormatValidator
{
	void Validate(IDataFormat format, IEnumerable<FieldDefinition> fields);
}