using System.Collections.Generic;

namespace MkfsInspectionReportExporter.Models
{
    /// <summary>
    /// Aggregate result from the SolidWorks drawing extraction pass.
    /// </summary>
    public sealed class ExtractionResult
    {
        public List<CharacteristicInstance> Characteristics { get; set; }
            = new List<CharacteristicInstance>();

        public List<NoteRecord> Notes { get; set; }
            = new List<NoteRecord>();

        /// <summary>Resolved Part Number from drawing custom properties (may be null).</summary>
        public string ResolvedPartNumber { get; set; }

        /// <summary>Key name used to resolve Part Number (for logging).</summary>
        public string PartNumberKeyUsed { get; set; }

        /// <summary>Resolved Revision from drawing custom properties (may be null).</summary>
        public string ResolvedRevision { get; set; }

        /// <summary>Key name used to resolve Revision (for logging).</summary>
        public string RevisionKeyUsed { get; set; }

        /// <summary>Warnings accumulated during extraction.</summary>
        public List<string> Warnings { get; set; } = new List<string>();
    }
}
