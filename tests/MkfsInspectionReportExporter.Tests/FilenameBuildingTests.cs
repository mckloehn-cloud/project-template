using Xunit;
using MkfsInspectionReportExporter.Excel;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Tests
{
    public class FilenameBuildingTests
    {
        #region ColIndex tests

        [Fact]
        public void ColIndex_A_Returns1()
        {
            Assert.Equal(1, InspectionReportWriter.ColIndex("A"));
        }

        [Fact]
        public void ColIndex_B_Returns2()
        {
            Assert.Equal(2, InspectionReportWriter.ColIndex("B"));
        }

        [Fact]
        public void ColIndex_Z_Returns26()
        {
            Assert.Equal(26, InspectionReportWriter.ColIndex("Z"));
        }

        [Fact]
        public void ColIndex_AA_Returns27()
        {
            Assert.Equal(27, InspectionReportWriter.ColIndex("AA"));
        }

        [Fact]
        public void ColIndex_AZ_Returns52()
        {
            Assert.Equal(52, InspectionReportWriter.ColIndex("AZ"));
        }

        [Fact]
        public void ColIndex_CE_Returns83()
        {
            // C=3, E=5 → 3*26 + 5 = 83
            Assert.Equal(83, InspectionReportWriter.ColIndex("CE"));
        }

        [Fact]
        public void ColIndex_D_Returns4()
        {
            Assert.Equal(4, InspectionReportWriter.ColIndex("D"));
        }

        [Fact]
        public void ColIndex_Empty_Returns1()
        {
            Assert.Equal(1, InspectionReportWriter.ColIndex(""));
        }

        [Fact]
        public void ColIndex_Null_Returns1()
        {
            Assert.Equal(1, InspectionReportWriter.ColIndex(null));
        }

        [Fact]
        public void ColIndex_Lowercase_Returns1()
        {
            // Should handle lowercase by converting to upper
            Assert.Equal(1, InspectionReportWriter.ColIndex("a"));
        }

        [Fact]
        public void ColIndex_LowercaseCE_Returns83()
        {
            Assert.Equal(83, InspectionReportWriter.ColIndex("ce"));
        }

        #endregion

        #region ExportSettings / naming convention validation

        [Fact]
        public void ExportSettings_DateDefaultsToToday()
        {
            var settings = new ExportSettings();

            Assert.Equal(System.DateTime.Today, settings.Date);
        }

        [Fact]
        public void ExportSettings_ExportPdfDefaultsTrue()
        {
            var settings = new ExportSettings();

            Assert.True(settings.ExportPdf);
        }

        [Fact]
        public void ExportSettings_IncludeTitleBlockNotesDefaultsFalse()
        {
            var settings = new ExportSettings();

            Assert.False(settings.IncludeTitleBlockNotes);
        }

        [Fact]
        public void ExportSettings_TemplateProfileKeyDefaultsToInProcess()
        {
            var settings = new ExportSettings();

            Assert.Equal("InProcess", settings.TemplateProfileKey);
        }

        #endregion
    }
}
