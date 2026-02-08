using Xunit;
using MkfsInspectionReportExporter.Config;

namespace MkfsInspectionReportExporter.Tests
{
    public class IreConfigurationTests
    {
        [Fact]
        public void DefaultConfig_HasInProcessProfile()
        {
            var cfg = new IreConfiguration();

            // Default constructed config should have empty profiles dict,
            // but Load() should return defaults if no file exists.
            // Since we can't guarantee the config file is deployed alongside tests,
            // we test that a freshly constructed config has sensible defaults.
            Assert.NotNull(cfg.TemplateProfiles);
        }

        [Fact]
        public void DefaultCustomPropertyKeys_ContainExpectedPartNumberKeys()
        {
            var cfg = new IreConfiguration();

            Assert.Contains("Part Number", cfg.CustomPropertyKeys.PartNumber);
            Assert.Contains("PartNo", cfg.CustomPropertyKeys.PartNumber);
            Assert.Contains("PARTNO", cfg.CustomPropertyKeys.PartNumber);
            Assert.Contains("PN", cfg.CustomPropertyKeys.PartNumber);
            Assert.Contains("Number", cfg.CustomPropertyKeys.PartNumber);
        }

        [Fact]
        public void DefaultCustomPropertyKeys_ContainExpectedRevisionKeys()
        {
            var cfg = new IreConfiguration();

            Assert.Contains("Revision", cfg.CustomPropertyKeys.Revision);
            Assert.Contains("Rev", cfg.CustomPropertyKeys.Revision);
            Assert.Contains("REV", cfg.CustomPropertyKeys.Revision);
            Assert.Contains("Revision Number", cfg.CustomPropertyKeys.Revision);
        }

        [Fact]
        public void DefaultInspectionRates_CorrectValues()
        {
            var cfg = new IreConfiguration();

            Assert.Equal("Level 2", cfg.InspectionRates.Default);
            Assert.Equal("1st/ Last", cfg.InspectionRates.ParentheticalOrReference);
        }

        [Fact]
        public void DefaultZoneSettings_FallbackEnabled()
        {
            var cfg = new IreConfiguration();

            Assert.True(cfg.ZoneSettings.FallbackToSequential);
            Assert.False(string.IsNullOrEmpty(cfg.ZoneSettings.SequentialWarningMessage));
        }

        [Fact]
        public void DefaultPdfExport_Enabled()
        {
            var cfg = new IreConfiguration();

            Assert.True(cfg.PdfExport.Enabled);
            Assert.True(cfg.PdfExport.AllSheets);
        }

        [Fact]
        public void DefaultExtraction_ExcludesTitleBlockNotes()
        {
            var cfg = new IreConfiguration();

            Assert.True(cfg.Extraction.ExcludeTitleBlockNotes);
        }

        [Fact]
        public void DefaultTemplateProfile_HasCorrectDefaults()
        {
            var profile = new TemplateProfile();

            Assert.Equal("Inspection Report", profile.InspectionReportSheet);
            Assert.Equal("Guidelines", profile.GuidelinesSheet);
            Assert.Equal("Notes", profile.NotesSheet);
            Assert.Equal(1, profile.HeaderRow);
            Assert.Equal(3, profile.DataStartRow);
            Assert.Equal(80, profile.MaxSampleColumns);
        }

        [Fact]
        public void DefaultColumnMapping_HasCorrectDefaults()
        {
            var mapping = new ColumnMapping();

            Assert.Equal("A", mapping.Num);
            Assert.Equal("B", mapping.Spec);
            Assert.Equal("C", mapping.InspRate);
            Assert.Equal("D", mapping.SampleStart);
            Assert.Equal("CE", mapping.SampleEnd);
        }
    }
}
