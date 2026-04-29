using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config.Validators;

public abstract class FormatValidatorBase<T> : IFormatValidator
	where T : class, IDataFormat
{
	public void Validate(IDataFormat format, IEnumerable<FieldDefinition> fields)
	{
		if (format is not T)
		{
			throw new ArgumentException($"Expected format of type {typeof(T).Name}", nameof(format));
		}

		InnerValidate(fields);
	}

	protected abstract void InnerValidate(IEnumerable<FieldDefinition> fields);
}