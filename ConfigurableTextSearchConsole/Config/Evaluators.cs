namespace ConfigurableTextSearchConsole.Config;

public class RelatedDocumentRule
{
	public string FieldName { get; set; } = string.Empty;

	// TODO Support extra configurable parameters here but I'm just gonna keep it super simple for now
	//		e.g. for dates we can do time ranges, numbers could do percentage/fixed value differential 
}