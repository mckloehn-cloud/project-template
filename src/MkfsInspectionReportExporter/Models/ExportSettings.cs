using System;

namespace MkfsInspectionReportExporter.Models
{
    /// <summary>
    /// User-supplied and auto-filled settings for a single export run.
    /// </summary>
    public sealed class ExportSettings
    {
        // ----- required -----
        public string OutputFolder { get; set; }
        public string JobNumber { get; set; }

        // ----- auto-filled but editable -----
        public string PartNumber { get; set; }
        public string Revision { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;

        // ----- options -----
        public bool ExportPdf { get; set; } = true;
        public bool IncludeTitleBlockNotes { get; set; } = false;

        // ----- template -----
        public string TemplatePath { get; set; }
        public string TemplateProfileKey { get; set; } = "InProcess";
    }
}
