using System.Text.Json.Serialization;

namespace ConfigurableTextSearchConsole.Config.Interfaces;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(RawTransform), "Raw")]
[JsonDerivedType(typeof(IntegerTransform), "Integer")]
[JsonDerivedType(typeof(UnixTimestampTransform), "UnixTimestamp")]
[JsonDerivedType(typeof(Iso8601Transform), "Iso8601")]
public interface ITransform
{
	string? Apply(string? input);
}

public interface IDateTransform : ITransform
{
	string InputFormat { get; set; }
}