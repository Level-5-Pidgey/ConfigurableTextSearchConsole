using System.Text.Json.Serialization;

namespace ConfigurableTextSearchConsole.Config.Interfaces;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(EmailBodyExtractor), "EmailBody")]
[JsonDerivedType(typeof(RegexExtractor), "Regex")]
[JsonDerivedType(typeof(DirectExtractor), "Direct")]
public interface IFieldExtractor
{
	string? Extract(string source);
}