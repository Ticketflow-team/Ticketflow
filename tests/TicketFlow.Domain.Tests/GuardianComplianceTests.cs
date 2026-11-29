namespace TicketFlow.Domain.Tests;

using System.Text.Json;
using TicketFlow.Guardian.Services;
using Xunit;

public class GuardianComplianceTests
{
    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                File.Exists(Path.Combine(current.FullName, "TicketFlow.sln")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    [Fact]
    public async Task CompliancePackGenerator_ShouldGenerateAllMandatoryDossierArtifacts()
    {
        // Arrange
        var repoRoot = FindRepoRoot();
        var tempOutputDir = Path.Combine(Path.GetTempPath(), "tf-compliance-" + Guid.NewGuid());
        var generator = new CompliancePackGenerator();
        var releaseVersion = "v1.2.3";

        try
        {
            // Act
            var outputDir = await generator.GenerateCompliancePackAsync(releaseVersion, repoRoot, tempOutputDir);

            // Assert
            Assert.Equal(tempOutputDir, outputDir);
            Assert.True(Directory.Exists(outputDir));

            var expectedFiles = new[]
            {
                "sbom.cdx.json",
                "cbom.cdx.json",
                "aibom.cdx.json",
                "vex.openvex.json",
                "slsa-provenance.intoto.jsonl",
                "risk-gate-decisions.json",
                "threat-model-coverage.md",
                "pci-6.4.3-scripts-inventory.md",
                "security-advisory-template.md",
                "README.md"
            };

            foreach (var expectedFile in expectedFiles)
            {
                var filePath = Path.Combine(outputDir, expectedFile);
                Assert.True(File.Exists(filePath), $"Compliance dossier must contain: {expectedFile}");
                var length = new FileInfo(filePath).Length;
                Assert.True(length > 0, $"File {expectedFile} must not be empty");
            }

            // Verify PCI-DSS 6.4.3 script inventory
            var pciContent = await File.ReadAllTextAsync(Path.Combine(outputDir, "pci-6.4.3-scripts-inventory.md"));
            Assert.Contains("PCI-DSS v4.0 Requirement 6.4.3", pciContent);
            Assert.Contains("sha384-", pciContent);
            Assert.Contains("ticketflow-checkout.js", pciContent);
            Assert.Contains("qr-rotation.js", pciContent);

            // Verify CRA Article 14 Advisory Template
            var craContent = await File.ReadAllTextAsync(Path.Combine(outputDir, "security-advisory-template.md"));
            Assert.Contains("Cyber Resilience Act (CRA) Article 14", craContent);
            Assert.Contains("24 Hours", craContent);
            Assert.Contains("72 Hours", craContent);
            Assert.Contains("TICKETFLOW-SA-", craContent);

            // Verify Risk Gate Decisions JSON
            var riskGateJson = await File.ReadAllTextAsync(Path.Combine(outputDir, "risk-gate-decisions.json"));
            using var doc = JsonDocument.Parse(riskGateJson);
            var root = doc.RootElement;
            Assert.Equal(releaseVersion, root.GetProperty("releaseVersion").GetString());
            Assert.Equal("ALLOW", root.GetProperty("verdict").GetString());
            var rules = root.GetProperty("rulesApplied");
            Assert.Equal(5, rules.GetArrayLength());

            // Verify README Manifest
            var readmeContent = await File.ReadAllTextAsync(Path.Combine(outputDir, "README.md"));
            Assert.Contains($"TicketFlow Continuous Compliance Dossier — {releaseVersion}", readmeContent);
            Assert.Contains("EU Cyber Resilience Act (CRA)", readmeContent);
            Assert.Contains("PCI-DSS v4.0", readmeContent);
            Assert.Contains("SLSA v1.0", readmeContent);
        }
        finally
        {
            if (Directory.Exists(tempOutputDir))
            {
                Directory.Delete(tempOutputDir, recursive: true);
            }
        }
    }
}
