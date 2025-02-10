using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace RDLCReportDataSetGenerator
{
    public class RDLCReportGenerator
    {
        private readonly string modelsDirectory;
        private readonly string xsdOutputDirectory;

        public RDLCReportGenerator(string modelsDirectory, string xsdOutputDirectory)
        {
            this.modelsDirectory = modelsDirectory;
            this.xsdOutputDirectory = xsdOutputDirectory;
        }

        public void GenerateXsd(Dictionary<string, string> spToModelMapping, string dataSetName)
        {
            DataSet dataSet = new DataSet(dataSetName); // Create DataSet with the provided name

            foreach (var spModelPair in spToModelMapping)
            {
                string dataTableName = spModelPair.Key; // The name of the DataTable
                string modelName = spModelPair.Value;   // The name of the model

                string modelFilePath = Path.Combine(modelsDirectory, $"{modelName}.cs");

                if (File.Exists(modelFilePath))
                {
                    var properties = ExtractPropertiesFromModel(modelFilePath);
                    DataTable table = CreateDataTableForModel(dataTableName, properties);
                    dataSet.Tables.Add(table); // Add DataTable to DataSet
                }
                else
                {
                    Console.WriteLine($"Model file for {modelName} not found.");
                }
            }

            string filePath = Path.Combine(xsdOutputDirectory, $"{dataSetName}.xsd");
            dataSet.WriteXmlSchema(filePath); // Write the schema to the file
            Console.WriteLine($"XSD schema successfully written to {Path.GetFullPath(filePath)}");
        }

        private List<string> ExtractPropertiesFromModel(string modelFilePath)
        {
            var properties = new List<string>();
            var modelCode = File.ReadAllText(modelFilePath);
            var tree = CSharpSyntaxTree.ParseText(modelCode);
            var root = tree.GetRoot();

            // Find all property declarations
            var propertyDeclarations = root.DescendantNodes()
                                            .OfType<PropertyDeclarationSyntax>();

            foreach (var property in propertyDeclarations)
            {
                properties.Add(property.Identifier.Text);
            }

            return properties;
        }
        
        private DataTable CreateDataTableForModel(string dataTableName, List<string> properties)
        {
            DataTable table = new DataTable(dataTableName); // Create DataTable with model name

            // Add columns based on properties
            foreach (var prop in properties)
            {
                table.Columns.Add(prop, typeof(string)); // Assuming string type for simplicity
            }

            return table;
        }
        
        private void AddModelToXsd(XmlDocument xsd, XmlElement schemaNode, string modelName, List<string> properties)
        {
            // Define table (xs:element) for each model
            var elementNode = xsd.CreateElement("xs", "element", "http://www.w3.org/2001/XMLSchema");
            elementNode.SetAttribute("name", modelName);

            var complexTypeNode = xsd.CreateElement("xs", "complexType", "http://www.w3.org/2001/XMLSchema");
            var sequenceNode = xsd.CreateElement("xs", "sequence", "http://www.w3.org/2001/XMLSchema");

            foreach (var prop in properties)
            {
                var elementPropNode = xsd.CreateElement("xs", "element", "http://www.w3.org/2001/XMLSchema");
                elementPropNode.SetAttribute("name", prop);
                elementPropNode.SetAttribute("type", "xs:string"); // Assuming string for simplicity
                sequenceNode.AppendChild(elementPropNode);
            }

            complexTypeNode.AppendChild(sequenceNode);
            elementNode.AppendChild(complexTypeNode);
            schemaNode.AppendChild(elementNode);
        }

        private void SaveXsdToFile(string xsdContent)
        {
            var xsdFilePath = Path.Combine(xsdOutputDirectory, "ReportDataSet.xsd");
            File.WriteAllText(xsdFilePath, xsdContent);
            Console.WriteLine($"XSD file saved to {xsdFilePath}");
        }
    }

}
