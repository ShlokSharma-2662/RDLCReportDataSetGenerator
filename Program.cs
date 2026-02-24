using Microsoft.Extensions.Logging;
using RDLCReportDataSetGenerator;

/// <summary>
/// The main entry point for the RDLC Report DataSet Generator utility.
/// </summary>
public class Program
{
    /// <summary>
    /// Configures and runs the XSD generation process.
    /// </summary>
    /// <returns>Exit code: 0 for success, 1 for failure.</returns>
    public static int Main()
    {
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder
                .SetMinimumLevel(LogLevel.Information)
                .AddConsole();
        });
        var logger = loggerFactory.CreateLogger<Program>();

        try
        {
            string dataSetName = "TestSet";

            Dictionary<string, string> spToModelMapping = new Dictionary<string, string>
            {
                { "AccountList", "Account_lst_Result" },
                { "AAutoEmailConfigList", "A_AutoEmailConfig_lst_Result" }
            };

            string modelsDirectory = @"D:\Azure DevOps\ECMIS_V3\ECMIS.V3.Abstraction\SpModels";
            string xsdOutputDirectory = @"D:\Azure DevOps\ECMIS_V3\ECMIS.V3\Areas\RDLCReports\ReportDataSet";

            ValidatePaths(modelsDirectory, xsdOutputDirectory);

            var reportGenerator = new RDLCReportGenerator(modelsDirectory, xsdOutputDirectory, loggerFactory.CreateLogger<RDLCReportGenerator>());
            reportGenerator.GenerateXsd(spToModelMapping, dataSetName);
            return 0;
        }
        catch (ArgumentException ex)
        {
            logger.LogError("Configuration error: {Message}", ex.Message);
            return 1;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError("Operation error: {Message}", ex.Message);
            return 1;
        }
        catch (IOException ex)
        {
            logger.LogError(ex, "I/O error: {Message}", ex.Message);
            return 1;
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogError("Access denied: {Message}", ex.Message);
            return 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error: {Message}", ex.Message);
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