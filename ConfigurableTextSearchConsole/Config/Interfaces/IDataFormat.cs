using System.Text.Json.Serialization;

namespace ConfigurableTextSearchConsole.Config.Interfaces;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(CsvDataFormat), "Csv")]
public interface IDataFormat
{
}