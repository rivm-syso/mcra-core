using System.IO.Compression;
using System.Net;
using MCRA.Data.Management.DataTemplateGeneration;
using MCRA.Data.Management.Test.Helpers;
using MCRA.General;
using MCRA.General.ModuleDefinitions;
using MCRA.General.TableDefinitions;

namespace MCRA.Data.Management.Test.UnitTests.DataTemplateGeneration {

    [TestClass]
    public class CsvDatasetTemplateGeneratorTests {
        private static string _outputBasePath = "CsvDatasetTemplateGeneratorTests";

        [TestMethod]
        [DataRow(SourceTableGroup.Survey)]
        [DataRow(SourceTableGroup.Foods)]
        [DataRow(SourceTableGroup.Effects)]
        [DataRow(SourceTableGroup.SingleValueNonDietaryExposures)]
        [DataRow(SourceTableGroup.Concentrations)]
        [DataRow(SourceTableGroup.TotalDietStudy)]
        [DataRow(SourceTableGroup.KineticModels)]
        [DataRow(SourceTableGroup.InterSpeciesFactors)]
        [DataRow(SourceTableGroup.HumanMonitoringData)]
        [DataRow(SourceTableGroup.ConcentrationDistributions)]
        [DataRow(SourceTableGroup.PbkModels)]
        [DataRow(SourceTableGroup.BurdensOfDisease)]
        [DataRow(SourceTableGroup.AdverseOutcomePathwayNetworks)]
        [DataRow(SourceTableGroup.DeterministicSubstanceConversionFactors)]
        public void CsvDatasetTemplateGenerator_TestCreate(SourceTableGroup tableGroup) {
            var outputFolder = TestUtilities.GetOrCreateTestOutputPath(_outputBasePath);
            var targetFile = Path.Combine(outputFolder, $"CsvTemplate_{tableGroup}.zip");
            var creator = new CsvDatasetTemplateGenerator(targetFile);

            creator.Create(tableGroup);

            // Assert file exists
            Assert.IsTrue(File.Exists(targetFile));

            // Assert csv files and README exist in archive
            var tableDefs = McraTableDefinitions.Instance.GetTableGroupRawTables(tableGroup)
                .Select(McraTableDefinitions.Instance.GetTableDefinition)
                .ToList();
            using (ZipArchive archive = ZipFile.OpenRead(targetFile)) {
                Assert.IsTrue(archive.Entries.Any(r => r.Name == "README.md"));
                CollectionAssert.IsSubsetOf(
                    tableDefs.Select(r => $"{r.TableName}.csv").ToArray(),
                    archive.Entries.Select(r => r.Name).ToArray()
                );
            }
        }

        private static readonly HttpClient _httpClient = new();

        [TestMethod]
        [TestCategory("Sandbox Tests")]
        public async Task DocLinkGeneratedDataFormatsUrlTest() {
            var errors = new List<string>();

            foreach (var tableGroup in Enum.GetValues<SourceTableGroup>()) {
                if (tableGroup == SourceTableGroup.Unknown) continue;


                var modDefsDict = McraModuleDefinitions.Instance.ModuleDefinitionsByTableGroup;
                if (modDefsDict.TryGetValue(tableGroup, out var module)) {
                    var moduleId = module.Id.SplitCamelCase();
                    var moduleTitle = module.Name.Replace(" ", "-").ToLower();

                    var link = DatasetTemplateGeneratorBase.getDataFormatsHyperLink(tableGroup);
                    var linkPath = link[DatasetTemplateGeneratorBase.McraDocBaseUrl.Length..];
#if DEBUG
                    //list of all modules, mark where the module name as used in the doc link above
                    //doesn't match the module ID (camel case splitted)
                    //(the documentation uses the module name where spaces are replaced with hyphens)
                    var discrepancy = !moduleId.Equals(moduleTitle, StringComparison.OrdinalIgnoreCase);
                    System.Diagnostics.Debug.WriteLine($"{(discrepancy ? "*" : " ")} {module.Id}, {module.Name}, {link}");
#endif

                    try {
                        using var response = await _httpClient.GetAsync(link);
                        // Assert: Verify 200 OK
                        if (HttpStatusCode.OK != response.StatusCode) {
                            errors.Add($"Response {response.StatusCode} getting '{linkPath}'");
                            continue;
                        }

                        // Act: Stream and read only the first 20 lines
                        await using Stream stream = await response.Content.ReadAsStreamAsync();
                        using var reader = new StreamReader(stream);

                        int lineCount = 0;

                        var subString = $"<title>{moduleTitle}-data-formats";
                        bool hasSubString = false;
                        while (lineCount < 20 && !hasSubString && await reader.ReadLineAsync() is string line) {
                            hasSubString = line.Replace(' ', '-').Contains(subString, StringComparison.CurrentCultureIgnoreCase);
                            lineCount++;
                        }
                        if (!hasSubString) {
                            errors.Add($"Missing title in '{linkPath}'");
                        }
                    } catch {
                        errors.Add($"Exception getting '{linkPath}'");
                    }
                }
            }
            if (errors.Count > 0) {
                Assert.Fail($"One or more HTTP links didn't return a valid page:\n{string.Join('\n', errors)}");
            }
        }
    }
}
