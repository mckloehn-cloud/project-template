namespace MkfsInspectionReportExporter.Models
{
    /// <summary>
    /// A single note extracted from the drawing, destined for the Notes sheet.
    /// </summary>
    public sealed class NoteRecord
    {
        /// <summary>Drawing sheet name.</summary>
        public string SheetName { get; set; }

        /// <summary>View name, or "Sheet" for sheet-level notes.</summary>
        public string ViewName { get; set; }

        /// <summary>Drawing zone (best effort). Null if unavailable.</summary>
        public string Zone { get; set; }

        /// <summary>Annotation name / ID.</summary>
        public string NoteID { get; set; }

        /// <summary>Full note text.</summary>
        public string NoteText { get; set; }
    }
}
