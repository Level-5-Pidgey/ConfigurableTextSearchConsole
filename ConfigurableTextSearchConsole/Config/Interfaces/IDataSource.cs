using System.Text.Json.Serialization;

namespace ConfigurableTextSearchConsole.Config.Interfaces;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(FileSource), "FileSource")]
public interface IDataSource
{
	Stream OpenStream();
}