using Xunit;
using MkfsInspectionReportExporter.Extraction;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Tests
{
    public class InspectionRateClassifierTests
    {
        [Fact]
        public void Dimension_NeitherParentheticalNorReference_ReturnsLevel2()
        {
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.Dimension,
                ShowParentheses = false,
                IsReference = false,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("Level 2", rate);
        }

        [Fact]
        public void Dimension_Parenthetical_ReturnsFirstLast()
        {
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.Dimension,
                ShowParentheses = true,
                IsReference = false,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("1st/ Last", rate);
        }

        [Fact]
        public void Dimension_Reference_ReturnsFirstLast()
        {
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.Dimension,
                ShowParentheses = false,
                IsReference = true,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("1st/ Last", rate);
        }

        [Fact]
        public void Dimension_BothParentheticalAndReference_ReturnsFirstLast()
        {
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.Dimension,
                ShowParentheses = true,
                IsReference = true,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("1st/ Last", rate);
        }

        [Fact]
        public void GdtFrame_Default_ReturnsLevel2()
        {
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.GdtFrame,
                ShowParentheses = false,
                IsReference = false,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("Level 2", rate);
        }

        [Fact]
        public void GdtFrame_WithParenthetical_StillReturnsLevel2()
        {
            // GD&T frames ignore parenthetical flag in v1
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.GdtFrame,
                ShowParentheses = true,
                IsReference = false,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("Level 2", rate);
        }

        [Fact]
        public void GdtFrame_WithReference_StillReturnsLevel2()
        {
            // GD&T frames ignore reference flag in v1
            var ci = new CharacteristicInstance
            {
                AnnotationType = AnnotationType.GdtFrame,
                ShowParentheses = false,
                IsReference = true,
            };

            string rate = InspectionRateClassifier.Classify(ci);

            Assert.Equal("Level 2", rate);
        }
    }
}
