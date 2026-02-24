# RDLC Report DataSet Generator

A .NET console utility that generates XSD schemas for RDLC reports from C# model classes. RDLC reports require an XSD schema to define the structure of the data they bind to—this tool reads your existing C# models and produces the corresponding schema automatically.

## Prerequisites

- .NET 8.0 SDK

## Build

```bash
dotnet build
```

## Run

```bash
dotnet run
```

## Configuration

Edit `Program.cs` to configure the generator:

| Setting | Description |
|---------|-------------|
| `dataSetName` | Name of the root DataSet element in the generated XSD |
| `spToModelMapping` | Dictionary mapping DataTable names → C# model class names |
| `modelsDirectory` | Path to the directory containing your `.cs` model files |
| `xsdOutputDirectory` | Path where the generated `.xsd` file will be saved |

### Example

```csharp
string dataSetName = "SampleDataSet";

Dictionary<string, string> spToModelMapping = new Dictionary<string, string>
{
    { "AccountList", "Account_lst_Result" },
    { "OrderList", "Order_lst_Result" }
};

string modelsDirectory = @"C:\MyProject\SpModels";
string xsdOutputDirectory = @"C:\MyProject\Reports\ReportDataSet";
```

## How It Works

1. **Load or create DataSet**: If the XSD file already exists, it is loaded; otherwise a new DataSet is created.
2. **Add or update tables**: For each mapping, the generator looks for `{ModelClassName}.cs` in the models directory.
3. If the DataTable already exists in the DataSet → **update** it (replace with the new schema). Other DataTables are left unchanged.
4. If the DataTable does not exist → **add** it as a new table.
5. Writes the merged schema back to the XSD file. Existing DataTables that are not in the current mappings are preserved.

## Supported Types

| C# Type | Maps To |
|---------|---------|
| `string` | `string` |
| `int`, `int?` | `int` |
| `long`, `long?` | `long` |
| `decimal`, `decimal?` | `decimal` |
| `double`, `double?` | `double` |
| `float`, `float?` | `float` |
| `bool`, `bool?` | `bool` |
| `DateTime`, `DateTime?` | `DateTime` |
| `Guid`, `Guid?` | `Guid` |
| `byte[]` | `byte[]` |
| Other | `string` (with a warning) |

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Failure (configuration error, I/O error, or no DataTables created) |

## Logging

Uses `Microsoft.Extensions.Logging` with a console provider. Log levels:

| Level | Usage |
|-------|-------|
| Information | DataTable add/update, success message |
| Warning | Missing model files, empty models, processing failures |
| Error | Configuration, I/O, and unexpected errors (Program) |
| Debug | XSD load/create, unmapped type fallbacks |

Set `LogLevel.Debug` in `Program.cs` (`SetMinimumLevel(LogLevel.Debug)`) for verbose output.

## Error Handling

- Validates that models and output directories exist before running.
- Reports missing model files and invalid C# syntax.
- Continues processing other models if one fails.
- Fails with a clear message if no DataTables are created (e.g., all models missing).
- Writes errors to stderr; success messages to stdout.

## License

See [LICENSE.txt](LICENSE.txt).
