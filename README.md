# ConfigurableTextSearchConsole

A small .NET Command-line utility designed to search through large sets of unorganised text via the commandline.  
*Please note this was designed and tested with Windows systems only.*

## Setup

1) Ensure you have the [.NET 10.0 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed.
2) Clone the project as usual
3) Build via `dotnet build` inside the solution directory
4) Create a `JSON` configuration file that suits the data you want to search through in your dataset.
   1) An example `config.json` file has been included in the repo, used for my searches in the [Enron email dataset](https://www.kaggle.com/datasets/wcukierski/enron-email-dataset).
   2) Please ensure if you re-use the same `config.json` that you update the paths for the index and dataset!
5) `cd` into the `.\ConfigurableTextSearchConsole\` project directory.
6) Here you can run the CLI app and view command settings via `dotnet run -- --help` or `dotnet run -- <COMMAND> --help`

After basic setup, you can run the **Index** or **Search** commands as so:

### Index

`dotnet run -- index --config config.json`

This will build the index into the specified `indexMethod.settings.path` configuration directory.  
_Please note existing indexes in this directory will be overwritten._

### Search

Once you have indexed, you are able to search through your data set. You can do it in two ways:
- **Single query (no pagination):** `dotnet run -- search "query" --config config.json`
  - e.g. `dotnet run -- search '"fraud" OR "accounts"' --config config.json`
  - e.g. `dotnet run -- search 700105486550 --config config.json`
- **Interactively:** `dotnet run -- search --config config.json`
