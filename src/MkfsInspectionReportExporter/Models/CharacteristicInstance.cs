using System;

namespace MkfsInspectionReportExporter.Models
{
    /// <summary>
    /// The type of annotation that produced this characteristic.
    /// </summary>
    public enum AnnotationType
    {
        Dimension = 0,
        GdtFrame = 1
    }

    /// <summary>
    /// Represents a single displayed characteristic instance extracted from a SolidWorks drawing.
    /// Each instance corresponds to one displayed annotation (dimension or GD&amp;T frame).
    /// Duplicates are intentional and preserved.
    /// </summary>
    public sealed class CharacteristicInstance
    {
        // ----- identity / ordering -----

        /// <summary>1-based instance index assigned after deterministic sorting.</summary>
        public int InstanceIndex { get; set; }

        /// <summary>Drawing sheet name (e.g. "Sheet1").</summary>
        public string SheetName { get; set; }

        /// <summary>Zero-based sheet order as traversed.</summary>
        public int SheetOrder { get; set; }

        /// <summary>View name (or null for sheet-level annotations).</summary>
        public string ViewName { get; set; }

        /// <summary>Zero-based view order within the sheet.</summary>
        public int ViewOrder { get; set; }

        /// <summary>Annotation name from the SW API.</summary>
        public string AnnotationName { get; set; }

        public AnnotationType AnnotationType { get; set; }

        // ----- position / zone -----

        /// <summary>Annotation X position (drawing units, typically meters).</summary>
        public double PositionX { get; set; }

        /// <summary>Annotation Y position.</summary>
        public double PositionY { get; set; }

        /// <summary>Computed drawing zone string (e.g. "C5"). Null if zone could not be computed.</summary>
        public string Zone { get; set; }

        // ----- display / spec -----

        /// <summary>The as-displayed callout text (best effort).</summary>
        public string DisplayText { get; set; }

        /// <summary>Formatted specification string for Excel.</summary>
        public string SpecString { get; set; }

        // ----- structured tolerance data (retained for v2) -----

        /// <summary>Nominal numeric value in system units (meters, radians). Null if not applicable.</summary>
        public double? NominalValue { get; set; }

        /// <summary>Tolerance type name from SW (e.g. "Symmetric", "Bilateral", "Limit").</summary>
        public string ToleranceType { get; set; }

        /// <summary>Minimum tolerance value (system units).</summary>
        public double? ToleranceMin { get; set; }

        /// <summary>Maximum tolerance value (system units).</summary>
        public double? ToleranceMax { get; set; }

        /// <summary>True if the dimension is displayed with parentheses.</summary>
        public bool ShowParentheses { get; set; }

        /// <summary>True if the dimension is a SolidWorks reference dimension.</summary>
        public bool IsReference { get; set; }

        /// <summary>Raw GD&amp;T frame token strings (only for GdtFrame type).</summary>
        public string[] GtolFrameTokens { get; set; }

        // ----- inspection rate -----

        /// <summary>Computed inspection rate string (e.g. "Level 2" or "1st/ Last").</summary>
        public string InspectionRate { get; set; }

        // ----- Num column value -----

        /// <summary>Value written to the Num column in Excel (zone string or sequential number).</summary>
        public string NumValue { get; set; }
    }
}
