using ConfigurableTextSearchConsole.Commands;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(config =>
{
	config.AddCommand<SearchCommand>("search");
	config.AddCommand<IndexCommand>("index");
});
app.SetDefaultCommand<SearchCommand>();
return app.Run(args);