using System;
using Xunit;
using MkfsInspectionReportExporter.Extraction;

namespace MkfsInspectionReportExporter.Tests
{
    public class SpecStringBuilderTests
    {
        [Fact]
        public void FormatValue_MillimeterConversion_CorrectResult()
        {
            // 0.025 meters * 1000 = 25.000 mm
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.025, 1000.0);

            Assert.Equal("25.000", result);
        }

        [Fact]
        public void FormatValue_InchConversion_CorrectResult()
        {
            // 0.0254 meters * 39.3700787402 ≈ 1.000 inches
            SpecStringBuilder.SetUnitsForTesting(39.3700787402, 3);

            string result = SpecStringBuilder.FormatValue(0.0254, 39.3700787402);

            Assert.Equal("1.000", result);
        }

        [Fact]
        public void FormatValue_LargeValue_ReducesDecimals()
        {
            // 0.15 meters * 1000 = 150 mm → ≥100 triggers 2 decimal places
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.15, 1000.0);

            Assert.Equal("150.00", result);
        }

        [Fact]
        public void FormatValue_SmallValue_KeepsThreeDecimals()
        {
            // 0.005 meters * 1000 = 5.000 mm
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.005, 1000.0);

            Assert.Equal("5.000", result);
        }

        [Fact]
        public void FormatValue_Zero_ReturnsZero()
        {
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.0, 1000.0);

            Assert.Equal("0.000", result);
        }

        [Fact]
        public void FormatValue_NegativeValue_IncludesMinusSign()
        {
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(-0.005, 1000.0);

            Assert.Equal("-5.000", result);
        }

        [Fact]
        public void FormatValue_MicrometerConversion_CorrectResult()
        {
            // 0.000001 meters * 1e6 = 1.000 μm
            SpecStringBuilder.SetUnitsForTesting(1e6, 3);

            string result = SpecStringBuilder.FormatValue(0.000001, 1e6);

            Assert.Equal("1.000", result);
        }

        [Fact]
        public void FormatValue_CentimeterConversion_CorrectResult()
        {
            // 0.05 meters * 100 = 5.000 cm
            SpecStringBuilder.SetUnitsForTesting(100.0, 3);

            string result = SpecStringBuilder.FormatValue(0.05, 100.0);

            Assert.Equal("5.000", result);
        }

        [Fact]
        public void FormatValue_MeterConversion_CorrectResult()
        {
            // 1.5 meters * 1.0 = 1.500 m
            SpecStringBuilder.SetUnitsForTesting(1.0, 3);

            string result = SpecStringBuilder.FormatValue(1.5, 1.0);

            Assert.Equal("1.500", result);
        }

        [Fact]
        public void FormatValue_FourDecimalPlaces_Honored()
        {
            SpecStringBuilder.SetUnitsForTesting(39.3700787402, 4);

            string result = SpecStringBuilder.FormatValue(0.0254, 39.3700787402);

            Assert.Equal("1.0000", result);
        }

        [Fact]
        public void FormatValue_TwoDecimalPlaces_Honored()
        {
            SpecStringBuilder.SetUnitsForTesting(1000.0, 2);

            string result = SpecStringBuilder.FormatValue(0.025, 1000.0);

            Assert.Equal("25.00", result);
        }

        [Fact]
        public void FormatValue_LargeValueWithFourDecimals_ReducesToTwo()
        {
            // 200mm with 4 decimal places → ≥100 → reduced to 2
            SpecStringBuilder.SetUnitsForTesting(1000.0, 4);

            string result = SpecStringBuilder.FormatValue(0.2, 1000.0);

            Assert.Equal("200.00", result);
        }

        [Fact]
        public void FormatValue_ExactlyOneHundred_ReducesDecimals()
        {
            // Boundary: exactly 100
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.1, 1000.0);

            Assert.Equal("100.00", result);
        }

        [Fact]
        public void FormatValue_JustUnderOneHundred_KeepsDecimals()
        {
            SpecStringBuilder.SetUnitsForTesting(1000.0, 3);

            string result = SpecStringBuilder.FormatValue(0.0999, 1000.0);

            Assert.Equal("99.900", result);
        }
    }
}
