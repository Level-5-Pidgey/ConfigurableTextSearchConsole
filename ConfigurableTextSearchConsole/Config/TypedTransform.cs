using System.Globalization;
using ConfigurableTextSearchConsole.Config.Interfaces;

namespace ConfigurableTextSearchConsole.Config;

public class RawTransform : ITransform
{
	public string? Apply(string? input) => input;
}

public class IntegerTransform : ITransform
{
	public string? Apply(string? input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return null;
		}

		return long.TryParse(input.Trim(), out var result)
			? result.ToString()
			: null;
	}
}

public class UnixTimestampTransform : IDateTransform
{
	public string InputFormat { get; set; } = string.Empty;

	public string? Apply(string? input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return null;
		}

		if (string.IsNullOrEmpty(InputFormat))
		{
			return DateTimeOffset.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)
				? dto.ToUnixTimeMilliseconds().ToString()
				: null;
		}

		return DateTimeOffset.TryParseExact(input.Trim(), InputFormat, CultureInfo.InvariantCulture,
			DateTimeStyles.None, out var dto2)
			? dto2.ToUnixTimeMilliseconds().ToString()
			: null;
	}
}

public class Iso8601Transform : IDateTransform
{
	public string InputFormat { get; set; } = string.Empty;

	public string? Apply(string? input)
	{
		if (string.IsNullOrEmpty(input))
		{
			return null;
		}

		if (string.IsNullOrEmpty(InputFormat))
		{
			return DateTimeOffset.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)
				? dto.ToString("o")
				: null;
		}

		return DateTimeOffset.TryParseExact(input.Trim(), InputFormat, CultureInfo.InvariantCulture,
			DateTimeStyles.None, out var dto2)
			? dto2.ToString("o")
			: null;
	}
}
