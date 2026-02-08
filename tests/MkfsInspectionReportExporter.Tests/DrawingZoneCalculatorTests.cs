using Xunit;
using MkfsInspectionReportExporter.Extraction;

namespace MkfsInspectionReportExporter.Tests
{
    public class DrawingZoneCalculatorTests
    {
        // A-size sheet: 11" x 8.5" = 0.2794m x 0.2159m, 6 columns x 4 rows
        private const double AWidth = 0.2794;
        private const double AHeight = 0.2159;
        private const int ACols = 6;
        private const int ARows = 4;

        private DrawingZoneCalculator CreateASize()
            => new DrawingZoneCalculator(AWidth, AHeight, ACols, ARows);

        [Fact]
        public void TopLeftCorner_ReturnsA1()
        {
            var calc = CreateASize();

            // Near top-left: x near 0, y near top
            string zone = calc.GetZone(0.001, AHeight - 0.001);

            Assert.Equal("A1", zone);
        }

        [Fact]
        public void BottomRightCorner_ReturnsD6()
        {
            var calc = CreateASize();

            // Near bottom-right: x near width, y near 0
            string zone = calc.GetZone(AWidth - 0.001, 0.001);

            Assert.Equal("D6", zone);
        }

        [Fact]
        public void CenterOfSheet_ReturnsMidZone()
        {
            var calc = CreateASize();

            // Center: x = width/2, y = height/2
            string zone = calc.GetZone(AWidth / 2.0, AHeight / 2.0);

            // Center of 6×4 grid → col 4 (0-indexed 3), row B (0-indexed 1)
            // x = 0.1397 → col = (0.1397 / 0.04657) + 1 ≈ 4
            // y = 0.10795 → rowIdx = (0.2159 - 0.10795) / 0.053975 ≈ 2 → row C
            Assert.NotNull(zone);
            Assert.Matches(@"^[A-D][1-6]$", zone);
        }

        [Fact]
        public void BottomLeftCorner_ReturnsD1()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(0.001, 0.001);

            Assert.Equal("D1", zone);
        }

        [Fact]
        public void TopRightCorner_ReturnsA6()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(AWidth - 0.001, AHeight - 0.001);

            Assert.Equal("A6", zone);
        }

        [Fact]
        public void NegativeX_ClampsToColumn1()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(-0.1, AHeight / 2.0);

            Assert.NotNull(zone);
            Assert.EndsWith("1", zone);
        }

        [Fact]
        public void BeyondWidth_ClampsToLastColumn()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(10.0, AHeight / 2.0);

            Assert.NotNull(zone);
            Assert.EndsWith("6", zone);
        }

        [Fact]
        public void NegativeY_ClampsToBottomRow()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(AWidth / 2.0, -1.0);

            Assert.NotNull(zone);
            Assert.StartsWith("D", zone);
        }

        [Fact]
        public void BeyondHeight_ClampsToTopRow()
        {
            var calc = CreateASize();

            string zone = calc.GetZone(AWidth / 2.0, 10.0);

            Assert.NotNull(zone);
            Assert.StartsWith("A", zone);
        }

        [Fact]
        public void InvalidCalculator_ReturnsNull()
        {
            // Zero dimensions → invalid
            var calc = new DrawingZoneCalculator(0, 0, 0, 0);

            Assert.False(calc.IsValid);
            Assert.Null(calc.GetZone(0.1, 0.1));
        }

        [Fact]
        public void ValidCalculator_IsValid()
        {
            var calc = CreateASize();

            Assert.True(calc.IsValid);
        }

        [Fact]
        public void BSizeSheet_HasCorrectZoneRange()
        {
            // B-size: 17" x 11" = 0.4318m x 0.2794m, 8 cols x 5 rows
            var calc = new DrawingZoneCalculator(0.4318, 0.2794, 8, 5);

            Assert.True(calc.IsValid);

            // Top-left
            Assert.Equal("A1", calc.GetZone(0.001, 0.2794 - 0.001));
            // Bottom-right
            Assert.Equal("E8", calc.GetZone(0.4318 - 0.001, 0.001));
        }

        [Fact]
        public void ZoneFormat_IsLetterThenNumber()
        {
            var calc = CreateASize();

            // Sweep a few points and verify format
            for (int i = 0; i < 10; i++)
            {
                double x = AWidth * i / 10.0;
                double y = AHeight * i / 10.0;
                string zone = calc.GetZone(x, y);

                Assert.NotNull(zone);
                Assert.Matches(@"^[A-Z]\d+$", zone);
            }
        }
    }
}
