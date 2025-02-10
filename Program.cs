using RDLCReportDataSetGenerator;

public class Program
{
    public static void Main()
    {
        string dataSetName = "ExportValueDeclarationDetails"; // Name of your dataSet
        // Example SP to DataTable name and Model name mappings
        Dictionary<string, string> spToModelMapping = new Dictionary<string, string>
        {
            { "ExportValueDeclarationDetails", "RExportValueDeclaration_Result" }
        };

        string modelsDirectory = @"D:\Azure DevOps\ECMIN3\ECMIS.V3.Abstraction\SpModels"; // User's model path
        string xsdOutputDirectory = @"D:\Azure DevOps\ECMIN3\ECMIS.V3\Areas\RDLCReports\ReportDataSet"; // Output XSD directory

        var reportGenerator = new RDLCReportGenerator(modelsDirectory, xsdOutputDirectory);
        reportGenerator.GenerateXsd(spToModelMapping, dataSetName);
    }
}