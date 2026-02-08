using System.Collections.Generic;
using System.Linq;
using Xunit;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Tests
{
    public class DeterministicSortTests
    {
        /// <summary>
        /// Reimplements the sort from DrawingExtractor for testing without SW dependencies.
        /// Must match the sort in DrawingExtractor.SortCharacteristics exactly.
        /// </summary>
        private static void Sort(List<CharacteristicInstance> list)
        {
            list.Sort((a, b) =>
            {
                int cmp = a.SheetOrder.CompareTo(b.SheetOrder);
                if (cmp != 0) return cmp;

                cmp = a.ViewOrder.CompareTo(b.ViewOrder);
                if (cmp != 0) return cmp;

                // Y descending (higher Y = higher on page = comes first)
                cmp = b.PositionY.CompareTo(a.PositionY);
                if (cmp != 0) return cmp;

                // X ascending (left to right)
                cmp = a.PositionX.CompareTo(b.PositionX);
                if (cmp != 0) return cmp;

                // Annotation type priority
                cmp = a.AnnotationType.CompareTo(b.AnnotationType);
                if (cmp != 0) return cmp;

                // Annotation name as final tiebreaker
                return string.Compare(a.AnnotationName, b.AnnotationName,
                    System.StringComparison.Ordinal);
            });
        }

        [Fact]
        public void SortBySheetOrder_LowerSheetFirst()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 1, viewOrder: 0, y: 0.1, x: 0.1, name: "A"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "B"),
            };

            Sort(list);

            Assert.Equal(0, list[0].SheetOrder);
            Assert.Equal(1, list[1].SheetOrder);
        }

        [Fact]
        public void SortByViewOrder_LowerViewFirst()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 2, y: 0.1, x: 0.1, name: "A"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "B"),
            };

            Sort(list);

            Assert.Equal(0, list[0].ViewOrder);
            Assert.Equal(2, list[1].ViewOrder);
        }

        [Fact]
        public void SortByYDescending_HigherYFirst()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.05, x: 0.1, name: "Low"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.20, x: 0.1, name: "High"),
            };

            Sort(list);

            Assert.Equal("High", list[0].AnnotationName);
            Assert.Equal("Low", list[1].AnnotationName);
        }

        [Fact]
        public void SortByXAscending_LeftFirst()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.15, name: "Right"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.05, name: "Left"),
            };

            Sort(list);

            Assert.Equal("Left", list[0].AnnotationName);
            Assert.Equal("Right", list[1].AnnotationName);
        }

        [Fact]
        public void SortByAnnotationType_DimensionBeforeGdtFrame()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "G",
                    type: AnnotationType.GdtFrame),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "D",
                    type: AnnotationType.Dimension),
            };

            Sort(list);

            Assert.Equal(AnnotationType.Dimension, list[0].AnnotationType);
            Assert.Equal(AnnotationType.GdtFrame, list[1].AnnotationType);
        }

        [Fact]
        public void SortByAnnotationName_AlphabeticalTiebreaker()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "Dim2"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "Dim1"),
            };

            Sort(list);

            Assert.Equal("Dim1", list[0].AnnotationName);
            Assert.Equal("Dim2", list[1].AnnotationName);
        }

        [Fact]
        public void InstanceIndex_AssignedSequentiallyAfterSort()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 1, viewOrder: 0, y: 0.1, x: 0.1, name: "B"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.2, x: 0.1, name: "A"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "C"),
            };

            Sort(list);
            for (int i = 0; i < list.Count; i++)
                list[i].InstanceIndex = i + 1;

            Assert.Equal(1, list[0].InstanceIndex);
            Assert.Equal(2, list[1].InstanceIndex);
            Assert.Equal(3, list[2].InstanceIndex);
        }

        [Fact]
        public void MultipleSheets_SortsCorrectly()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 1, viewOrder: 1, y: 0.2, x: 0.1, name: "S1V1"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "S0V0_low"),
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.2, x: 0.1, name: "S0V0_high"),
                MakeCi(sheetOrder: 0, viewOrder: 1, y: 0.15, x: 0.1, name: "S0V1"),
            };

            Sort(list);

            // Sheet 0, View 0 (Y desc): high, low
            Assert.Equal("S0V0_high", list[0].AnnotationName);
            Assert.Equal("S0V0_low", list[1].AnnotationName);
            // Sheet 0, View 1
            Assert.Equal("S0V1", list[2].AnnotationName);
            // Sheet 1
            Assert.Equal("S1V1", list[3].AnnotationName);
        }

        [Fact]
        public void StableSort_DuplicatesPreserved()
        {
            // Two items with identical sort keys — order should be stable
            var ci1 = MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "Dup");
            ci1.SpecString = "First";
            var ci2 = MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "Dup");
            ci2.SpecString = "Second";

            var list = new List<CharacteristicInstance> { ci1, ci2 };

            Sort(list);

            // Both should still be present (no deduplication)
            Assert.Equal(2, list.Count);
            Assert.All(list, ci => Assert.Equal("Dup", ci.AnnotationName));
        }

        [Fact]
        public void EmptyList_DoesNotThrow()
        {
            var list = new List<CharacteristicInstance>();

            Sort(list);

            Assert.Empty(list);
        }

        [Fact]
        public void SingleItem_RemainsUnchanged()
        {
            var list = new List<CharacteristicInstance>
            {
                MakeCi(sheetOrder: 0, viewOrder: 0, y: 0.1, x: 0.1, name: "Only"),
            };

            Sort(list);

            Assert.Single(list);
            Assert.Equal("Only", list[0].AnnotationName);
        }

        private static CharacteristicInstance MakeCi(int sheetOrder, int viewOrder,
            double y, double x, string name, AnnotationType type = AnnotationType.Dimension)
        {
            return new CharacteristicInstance
            {
                SheetOrder = sheetOrder,
                ViewOrder = viewOrder,
                PositionY = y,
                PositionX = x,
                AnnotationName = name,
                AnnotationType = type,
                SheetName = $"Sheet{sheetOrder}",
                ViewName = $"View{viewOrder}",
            };
        }
    }
}
