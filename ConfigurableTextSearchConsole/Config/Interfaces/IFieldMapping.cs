using System.Text.Json.Serialization;

namespace ConfigurableTextSearchConsole.Config.Interfaces;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(CsvFieldMapping), "Csv")]
public interface IFieldMapping
{
	string? GetFromSource(Dictionary<string, string> record);
	IFieldExtractor Extractor { get; set; }
	ITransform? Transform { get; set; }
}