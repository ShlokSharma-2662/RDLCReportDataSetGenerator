using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System.Data;

namespace RDLCReportDataSetGenerator
{
    public class RDLCReportGenerator
    {
        private readonly string _modelsDirectory;
        private readonly string _xsdOutputDirectory;
        private readonly ILogger<RDLCReportGenerator> _logger;

        public RDLCReportGenerator(string modelsDirectory, string xsdOutputDirectory, ILogger<RDLCReportGenerator> logger)
        {
            _modelsDirectory = modelsDirectory ?? throw new ArgumentNullException(nameof(modelsDirectory));
            _xsdOutputDirectory = xsdOutputDirectory ?? throw new ArgumentNullException(nameof(xsdOutputDirectory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Generates an XSD schema from a set of C# model classes.
        /// </summary>
        /// <param name="spToModelMapping">A dictionary mapping the desired DataTable name to a C# model class name.</param>
        /// <param name="dataSetName">The name for the root DataSet element in the XSD.</param>
        public void GenerateXsd(Dictionary<string, string> spToModelMapping, string dataSetName)
        {
            if (spToModelMapping == null)
                throw new ArgumentNullException(nameof(spToModelMapping));
            if (string.IsNullOrWhiteSpace(dataSetName))
                throw new ArgumentException("DataSet name cannot be null or empty.", nameof(dataSetName));

            string xsdFilePath = Path.Combine(_xsdOutputDirectory, $"{dataSetName}.xsd");

            // 1. Load existing DataSet if it exists; otherwise create a new one.
            DataSet dataSet;
            if (File.Exists(xsdFilePath))
            {
                _logger.LogDebug("Loading existing XSD from {Path}", xsdFilePath);
                dataSet = new DataSet();
                try
                {
                    dataSet.ReadXmlSchema(xsdFilePath);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Existing XSD file is invalid or corrupted: {xsdFilePath}", ex);
                }
                dataSet.DataSetName = dataSetName;
            }
            else
            {
                _logger.LogDebug("Creating new DataSet {DataSetName}", dataSetName);
                dataSet = new DataSet(dataSetName);
            }

            var processedCount = 0;
            var succeededCount = 0;
            var errors = new List<string>();

            foreach (var mapping in spToModelMapping)
            {
                string dataTableName = mapping.Key;
                string modelName = mapping.Value;
                string modelFilePath = Path.Combine(_modelsDirectory, $"{modelName}.cs");

                if (!File.Exists(modelFilePath))
                {
                    errors.Add($"Model file not found: {modelFilePath}");
                    continue;
                }

                try
                {
                    var properties = ExtractPropertiesFromModel(modelFilePath);

                    if (properties.Count == 0)
                    {
                        errors.Add($"No properties found in model '{modelName}' at {modelFilePath}");
                        continue;
                    }

                    var table = CreateDataTableForModel(dataTableName, properties);

                    // 2–4. Add or update only this DataTable; leave all others unchanged.
                    var existingTable = dataSet.Tables.Contains(dataTableName) ? dataSet.Tables[dataTableName] : null;
                    succeededCount++;

                    if (existingTable != null && DataTableSchemasEqual(existingTable, table))
                    {
                        _logger.LogDebug("Skipped DataTable {TableName} - no schema changes", dataTableName);
                        continue;
                    }

                    if (existingTable != null)
                        dataSet.Tables.Remove(dataTableName);
                    dataSet.Tables.Add(table);
                    processedCount++;
                    _logger.LogInformation("{Action} DataTable {TableName} from model {ModelName}", existingTable != null ? "Updated" : "Added", dataTableName, modelName);
                }
                catch (Exception ex)
                {
                    errors.Add($"Failed to process '{modelName}': {ex.Message}");
                }
            }

            if (errors.Count > 0)
            {
                foreach (var err in errors)
                    _logger.LogWarning("{Error}", err);
            }

            if (succeededCount == 0)
                throw new InvalidOperationException(
                    "No DataTables were created or updated. Ensure model files exist and contain valid property declarations. " +
                    (errors.Count > 0 ? string.Join(" ", errors) : ""));

            if (processedCount == 0)
            {
                _logger.LogInformation("No schema changes detected. XSD file unchanged.");
                return;
            }

            try
            {
                dataSet.WriteXmlSchema(xsdFilePath);
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException($"Cannot write to output directory: {_xsdOutputDirectory}");
            }
            catch (IOException ex)
            {
                throw new IOException($"Failed to write XSD file to {xsdFilePath}: {ex.Message}", ex);
            }

            _logger.LogInformation("XSD schema successfully generated at {Path} ({TableCount} table(s))", Path.GetFullPath(xsdFilePath), processedCount);
        }

        /// <summary>
        /// Compares two DataTables for schema equality (column names, types, AllowDBNull).
        /// Column order is ignored.
        /// </summary>
        private static bool DataTableSchemasEqual(DataTable a, DataTable b)
        {
            if (a.Columns.Count != b.Columns.Count)
                return false;

            foreach (DataColumn colA in a.Columns)
            {
                if (!b.Columns.Contains(colA.ColumnName))
                    return false;
                var colB = b.Columns[colA.ColumnName]!;
                if (colA.DataType != colB.DataType || colA.AllowDBNull != colB.AllowDBNull)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Extracts property names and their C# type names from a model file using Roslyn.
        /// </summary>
        /// <param name="modelFilePath">The path to the C# model file.</param>
        /// <returns>A dictionary mapping property names to their type names (e.g., "string", "int?").</returns>
        private Dictionary<string, string> ExtractPropertiesFromModel(string modelFilePath)
        {
            var properties = new Dictionary<string, string>();

            string modelCode;
            try
            {
                modelCode = File.ReadAllText(modelFilePath);
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException($"Cannot read model file: {modelFilePath}");
            }
            catch (IOException ex)
            {
                throw new IOException($"Failed to read model file {modelFilePath}: {ex.Message}", ex);
            }

            var tree = CSharpSyntaxTree.ParseText(modelCode);
            var root = tree.GetRoot();

            if (root.ContainsDiagnostics && root.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
            {
                var errors = string.Join("; ", root.GetDiagnostics()
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => d.GetMessage()));
                throw new InvalidOperationException($"Invalid C# syntax in {modelFilePath}: {errors}");
            }

            var propertyDeclarations = root.DescendantNodes().OfType<PropertyDeclarationSyntax>();

            foreach (var prop in propertyDeclarations)
            {
                properties.Add(prop.Identifier.Text, prop.Type.ToString());
            }

            return properties;
        }

        /// <summary>
        /// Creates a DataTable with columns that match the names and types of the model properties.
        /// </summary>
        /// <param name="dataTableName">The name for the DataTable.</param>
        /// <param name="properties">A dictionary of property names and their C# types.</param>
        /// <returns>A DataTable with a typed schema.</returns>
        private DataTable CreateDataTableForModel(string dataTableName, Dictionary<string, string> properties)
        {
            var table = new DataTable(dataTableName);

            foreach (var prop in properties)
            {
                // Map the C# type string to a System.Type and determine nullability
                var (columnType, allowDbNull) = MapCSharpTypeToSystemType(prop.Value);

                var column = new DataColumn(prop.Key, columnType)
                {
                    AllowDBNull = allowDbNull
                };

                table.Columns.Add(column);
            }

            return table;
        }

        /// <summary>
        /// Maps a C# type name string to a System.Type and a boolean indicating nullability.
        /// </summary>
        /// <param name="csharpTypeName">The C# type as a string (e.g., "int", "string", "DateTime?").</param>
        /// <returns>A tuple containing the mapped System.Type and a flag for DB null allowance.</returns>
        private (Type Type, bool AllowDbNull) MapCSharpTypeToSystemType(string csharpTypeName)
        {
            bool isNullable = csharpTypeName.EndsWith("?");
            string baseTypeName = isNullable ? csharpTypeName.TrimEnd('?') : csharpTypeName;

            Type type = baseTypeName switch
            {
                "string" => typeof(string),
                "int" => typeof(int),
                "long" => typeof(long),
                "decimal" => typeof(decimal),
                "double" => typeof(double),
                "float" => typeof(float),
                "bool" => typeof(bool),
                "DateTime" => typeof(DateTime),
                "Guid" => typeof(Guid),
                "byte[]" => typeof(byte[]),
                // Default to string for any unhandled or complex types.
                _ => typeof(string)
            };

            if (type == typeof(string) && !baseTypeName.Equals("string", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Unmapped type '{Type}'. Defaulting to string.", csharpTypeName);
            }

            // A column can be null if the C# type is a reference type (like string) or a nullable value type (like int?).
            bool allowDbNull = isNullable || !type.IsValueType;

            return (type, allowDbNull);
        }
    }
}