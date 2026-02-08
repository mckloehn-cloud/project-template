using System;
using System.IO;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using MkfsInspectionReportExporter.Config;
using MkfsInspectionReportExporter.Excel;
using MkfsInspectionReportExporter.Extraction;
using MkfsInspectionReportExporter.Logging;
using MkfsInspectionReportExporter.Models;
using MkfsInspectionReportExporter.Pdf;
using MkfsInspectionReportExporter.UI;
using Newtonsoft.Json;

namespace MkfsInspectionReportExporter
{
    /// <summary>
    /// Orchestrates the full export workflow:
    ///   1. Read custom properties (Part Number, Revision)
    ///   2. Show export dialog
    ///   3. Extract characteristics and notes
    ///   4. Write Excel workbook
    ///   5. Export PDF
    ///   6. Optionally dump JSON debug output
    /// </summary>
    public sealed class ExportOrchestrator
    {
        private readonly ISldWorks _swApp;
        private readonly ModelDoc2 _modelDoc;

        public ExportOrchestrator(ISldWorks swApp, ModelDoc2 modelDoc)
        {
            _swApp = swApp ?? throw new ArgumentNullException(nameof(swApp));
            _modelDoc = modelDoc ?? throw new ArgumentNullException(nameof(modelDoc));
        }

        public void Run()
        {
            ExportLogger logger = null;

            try
            {
                // 1. Read custom properties for auto-fill
                string partNumber = CustomPropertyReader.ResolvePartNumber(_modelDoc, out _);
                string revision = CustomPropertyReader.ResolveRevision(_modelDoc, out _);

                // Determine default template path (next to the add-in assembly)
                string assemblyDir = Path.GetDirectoryName(typeof(ExportOrchestrator).Assembly.Location) ?? ".";
                var cfg = IreConfiguration.Instance;
                string defaultTemplate = "";

                if (cfg.TemplateProfiles.TryGetValue("InProcess", out var profile))
                {
                    string candidate = Path.Combine(assemblyDir, profile.TemplateFileName);
                    if (File.Exists(candidate))
                        defaultTemplate = candidate;
                }

                // 2. Show export dialog
                ExportSettings settings;
                using (var dialog = new ExportDialog(partNumber, revision, defaultTemplate))
                {
                    var dialogResult = dialog.ShowDialog();
                    if (dialogResult != DialogResult.OK || dialog.Result == null)
                        return; // User cancelled

                    settings = dialog.Result;
                }

                // Initialise logger (write to output folder)
                string logPath = Path.Combine(settings.OutputFolder,
                    $"IRE_Export_{DateTime.Now:yyyyMMdd_HHmmss}.log");
                logger = new ExportLogger(logPath);

                logger.Info("=== MKFS Inspection Report Export ===");
                logger.Info($"Drawing: {_modelDoc.GetPathName()}");
                logger.Info($"Job: {settings.JobNumber}");
                logger.Info($"Part: {settings.PartNumber ?? "(not set)"}");
                logger.Info($"Rev: {settings.Revision ?? "(not set)"}");
                logger.Info($"Date: {settings.Date:yyyy-MM-dd}");
                logger.Info($"Template: {settings.TemplatePath}");

                // 3. Extract
                bool excludeTitleBlockNotes = !settings.IncludeTitleBlockNotes;
                var extractor = new DrawingExtractor(_modelDoc, logger, excludeTitleBlockNotes);
                ExtractionResult result = extractor.Extract();

                // Override part/rev from settings (user may have edited them)
                // but keep the resolved values for logging
                logger.Info($"Resolved PartNumber key: {result.PartNumberKeyUsed ?? "none"}");
                logger.Info($"Resolved Revision key: {result.RevisionKeyUsed ?? "none"}");

                // If user provided values in dialog, those take precedence
                if (!string.IsNullOrEmpty(settings.PartNumber))
                    result.ResolvedPartNumber = settings.PartNumber;
                if (!string.IsNullOrEmpty(settings.Revision))
                    result.ResolvedRevision = settings.Revision;

                logger.Info($"Characteristics extracted: {result.Characteristics.Count}");
                logger.Info($"Notes extracted: {result.Notes.Count}");

                if (result.Characteristics.Count == 0 && result.Notes.Count == 0)
                {
                    logger.Warn("No characteristics or notes found in the drawing.");
                }

                // 4. Write Excel
                var excelWriter = new InspectionReportWriter(settings, logger);
                string excelPath = excelWriter.Write(result);

                // 5. Export PDF
                string pdfPath = null;
                if (settings.ExportPdf)
                {
                    var pdfExporter = new PdfExporter(_swApp, _modelDoc, logger,
                        result.ResolvedPartNumber, result.ResolvedRevision);
                    pdfPath = pdfExporter.Export(settings);
                }

                // 6. Optional: JSON debug dump
                WriteDebugJson(settings.OutputFolder, result, settings.JobNumber, logger);

                // 7. Summary
                logger.Info("=== Export Complete ===");

                string summary = $"Export complete!\n\n" +
                    $"Characteristics: {result.Characteristics.Count}\n" +
                    $"Notes: {result.Notes.Count}\n\n" +
                    $"Excel: {excelPath}\n" +
                    (pdfPath != null ? $"PDF: {pdfPath}\n" : "") +
                    (logger.Warnings.Count > 0 ? $"\n{logger.Warnings.Count} warning(s) — see log for details." : "");

                _swApp.SendMsgToUser2(
                    summary,
                    (int)swMessageBoxIcon_e.swMbInformation,
                    (int)swMessageBoxBtn_e.swMbOk);
            }
            catch (Exception ex)
            {
                logger?.Error("Unhandled export error", ex);

                _swApp.SendMsgToUser2(
                    $"Export failed:\n{ex.Message}\n\nSee log file for details.",
                    (int)swMessageBoxIcon_e.swMbStop,
                    (int)swMessageBoxBtn_e.swMbOk);
            }
            finally
            {
                logger?.Dispose();
            }
        }

        /// <summary>
        /// Write a JSON dump of extracted records for debugging (nice-to-have per PRD).
        /// </summary>
        private void WriteDebugJson(string outputFolder, ExtractionResult result,
            string jobNumber, ExportLogger logger)
        {
            try
            {
                string jsonPath = Path.Combine(outputFolder,
                    $"{jobNumber}_debug_extract.json");

                var debugData = new
                {
                    exportTimestamp = DateTime.Now.ToString("o"),
                    partNumber = result.ResolvedPartNumber,
                    revision = result.ResolvedRevision,
                    characteristicCount = result.Characteristics.Count,
                    noteCount = result.Notes.Count,
                    characteristics = result.Characteristics,
                    notes = result.Notes,
                    warnings = result.Warnings,
                };

                string json = JsonConvert.SerializeObject(debugData, Formatting.Indented);
                File.WriteAllText(jsonPath, json);
                logger?.Info($"Debug JSON written: {jsonPath}");
            }
            catch (Exception ex)
            {
                logger?.Warn($"Could not write debug JSON: {ex.Message}");
            }
        }
    }
}
