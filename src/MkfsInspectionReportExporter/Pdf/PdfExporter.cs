using System;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using MkfsInspectionReportExporter.Logging;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Pdf
{
    /// <summary>
    /// Exports the active SolidWorks drawing to PDF (all sheets).
    /// </summary>
    public sealed class PdfExporter
    {
        private readonly ISldWorks _swApp;
        private readonly ModelDoc2 _modelDoc;
        private readonly ExportLogger _logger;
        private readonly string _resolvedPartNumber;
        private readonly string _resolvedRevision;

        /// <param name="resolvedPartNumber">Part number resolved from drawing custom properties (fallback if dialog fields are empty).</param>
        /// <param name="resolvedRevision">Revision resolved from drawing custom properties (fallback if dialog fields are empty).</param>
        public PdfExporter(ISldWorks swApp, ModelDoc2 modelDoc, ExportLogger logger,
            string resolvedPartNumber = null, string resolvedRevision = null)
        {
            _swApp = swApp ?? throw new ArgumentNullException(nameof(swApp));
            _modelDoc = modelDoc ?? throw new ArgumentNullException(nameof(modelDoc));
            _logger = logger;
            _resolvedPartNumber = resolvedPartNumber;
            _resolvedRevision = resolvedRevision;
        }

        /// <summary>
        /// Export the drawing to PDF.
        /// </summary>
        /// <param name="settings">Export settings (output folder, part/rev/job info).</param>
        /// <returns>Path to the exported PDF, or null on failure.</returns>
        public string Export(ExportSettings settings)
        {
            string pdfPath = BuildPdfPath(settings);
            string outputDir = Path.GetDirectoryName(pdfPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            _logger?.Info($"Exporting PDF to: {pdfPath}");

            try
            {
                // Configure export options for PDF
                int errors = 0;
                int warnings = 0;

                // Set PDF export options
                // swExportPDFData
                IExportPdfData pdfData = (IExportPdfData)_swApp.GetExportFileData(
                    (int)swExportDataFileType_e.swExportPdfData);

                if (pdfData != null)
                {
                    // Export all sheets
                    DrawingDoc drawDoc = (DrawingDoc)_modelDoc;
                    string[] sheetNames = (string[])drawDoc.GetSheetNames();

                    if (sheetNames != null && sheetNames.Length > 0)
                    {
                        // IExportPdfData::SetSheets expects sheet range type and sheet names
                        pdfData.SetSheets(
                            (int)swExportDataSheetsToExport_e.swExportData_ExportAllSheets,
                            sheetNames);
                    }
                }

                bool success = _modelDoc.Extension.SaveAs3(
                    pdfPath,
                    (int)swSaveAsVersion_e.swSaveAsCurrentVersion,
                    (int)swSaveAsOptions_e.swSaveAsOptions_Silent,
                    pdfData,
                    null,       // advanced save-as options
                    ref errors,
                    ref warnings);

                if (success)
                {
                    _logger?.Info($"PDF exported successfully: {pdfPath}");
                    return pdfPath;
                }
                else
                {
                    _logger?.Error($"PDF export failed. Errors={errors}, Warnings={warnings}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"PDF export exception: {ex.Message}", ex);
                return null;
            }
        }

        internal string BuildPdfPath(ExportSettings settings)
        {
            // Use dialog values first; if empty, fall back to resolved custom properties
            string partNo = !string.IsNullOrEmpty(settings.PartNumber)
                ? settings.PartNumber
                : _resolvedPartNumber;
            string rev = !string.IsNullOrEmpty(settings.Revision)
                ? settings.Revision
                : _resolvedRevision;
            string job = settings.JobNumber;

            string filename;
            if (!string.IsNullOrEmpty(partNo) && !string.IsNullOrEmpty(rev))
            {
                filename = $"{partNo}-{rev}-{job}_Drawing.pdf";
            }
            else if (!string.IsNullOrEmpty(partNo))
            {
                filename = $"{partNo}-{job}_Drawing.pdf";
            }
            else
            {
                // Last resort: use drawing file name per PRD fallback
                string drawingName = Path.GetFileNameWithoutExtension(
                    _modelDoc.GetPathName() ?? "Drawing");
                filename = $"{drawingName}-{job}_Drawing.pdf";
            }

            // Sanitize filename
            foreach (char c in Path.GetInvalidFileNameChars())
                filename = filename.Replace(c, '_');

            return Path.Combine(settings.OutputFolder, filename);
        }
    }
}
