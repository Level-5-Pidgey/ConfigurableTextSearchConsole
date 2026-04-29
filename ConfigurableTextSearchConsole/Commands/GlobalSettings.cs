using System.ComponentModel;
using Spectre.Console.Cli;

namespace ConfigurableTextSearchConsole.Commands;

public class GlobalSettings : CommandSettings
{
	[CommandOption("-c|--config")]
	[Description(
		"The path for the config file being used with the app. If not present, will try to load from ENV before erroring.")]
	public string? ConfigPath { get; set; }
}