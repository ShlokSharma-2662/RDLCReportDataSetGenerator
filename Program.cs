using RDLCReportDataSetGenerator;

/// <summary>
/// The main entry point for the RDLC Report DataSet Generator utility.
/// </summary>
public class Program
{
    /// <summary>
    /// Configures and runs the XSD generation process.
    /// This method defines the necessary mappings and paths to create an XSD schema
    /// from specified C# model classes, which is then used as a DataSet for RDLC reports.
    /// </summary>
    /// <returns>Exit code: 0 for success, 1 for failure.</returns>
    public static int Main()
    {
        try
        {
            // Name of the root DataSet in the generated XSD file.
            string dataSetName = "SampleDataSet";

            // Maps desired DataTable names to the C# model class names.
            Dictionary<string, string> spToModelMapping = new Dictionary<string, string>
            {
                { "AccountList", "Account_lst_Result" }
            };

            // The directory path where the C# model files are located.
            string modelsDirectory = @"D:\Azure DevOps\ECMIS_V3\ECMIS.V3.Abstraction\SpModels";

            // The directory path where the generated .xsd file will be saved.
            string xsdOutputDirectory = @"D:\Azure DevOps\ECMIS_V3\ECMIS.V3\Areas\RDLCReports\ReportDataSet";

            ValidatePaths(modelsDirectory, xsdOutputDirectory);

            var reportGenerator = new RDLCReportGenerator(modelsDirectory, xsdOutputDirectory);
            reportGenerator.GenerateXsd(spToModelMapping, dataSetName);
            return 0;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"Configuration error: {ex.Message}");
            return 1;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine($"Operation error: {ex.Message}");
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"I/O error: {ex.Message}");
            return 1;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Access denied: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            if (ex.InnerException != null)
                Console.Error.WriteLine($"  Inner: {ex.InnerException.Message}");
            return 1;
        }
    }

    private static void ValidatePaths(string modelsDirectory, string xsdOutputDirectory)
    {
        if (string.IsNullOrWhiteSpace(modelsDirectory))
            throw new ArgumentException("Models directory path cannot be null or empty.", nameof(modelsDirectory));
        if (string.IsNullOrWhiteSpace(xsdOutputDirectory))
            throw new ArgumentException("XSD output directory path cannot be null or empty.", nameof(xsdOutputDirectory));
        if (!Directory.Exists(modelsDirectory))
            throw new ArgumentException($"Models directory does not exist: {modelsDirectory}", nameof(modelsDirectory));
        if (!Directory.Exists(xsdOutputDirectory))
            throw new ArgumentException($"XSD output directory does not exist: {xsdOutputDirectory}", nameof(xsdOutputDirectory));
    }
}