namespace ConfigurableTextSearchConsole.Config;

public class ReturnInfo
{
	public List<RelatedDocumentRule> RelatedDocumentRules { get; set; } = new();

	public int MaxRelatedDocuments { get; set; } = 5;
}