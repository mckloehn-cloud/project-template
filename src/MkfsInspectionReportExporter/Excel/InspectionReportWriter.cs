using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using MkfsInspectionReportExporter.Config;
using MkfsInspectionReportExporter.Logging;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Excel
{
    /// <summary>
    /// Writes extracted characteristics and notes into the Excel inspection template.
    /// Handles:
    ///   - Loading the template workbook
    ///   - Populating the "Inspection Report" sheet with 2-row blocks
    ///   - Auto-expanding blocks when characteristics exceed existing rows
    ///   - Creating and populating the "Notes" sheet
    ///   - Setting page headers with Part Number, Rev, Job, Date
    /// </summary>
    public sealed class InspectionReportWriter
    {
        private readonly ExportSettings _settings;
        private readonly TemplateProfile _profile;
        private readonly ExportLogger _logger;

        public InspectionReportWriter(ExportSettings settings, ExportLogger logger)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _logger = logger;

            var cfg = IreConfiguration.Instance;
            if (!cfg.TemplateProfiles.TryGetValue(
                    settings.TemplateProfileKey ?? "InProcess", out _profile))
            {
                _profile = cfg.TemplateProfiles.Values.FirstOrDefault() ?? new TemplateProfile();
            }
        }

        /// <summary>
        /// Write the extraction results into the template and save.
        /// </summary>
        /// <param name="result">Extraction result containing characteristics and notes.</param>
        /// <returns>Path to the saved workbook.</returns>
        public string Write(ExtractionResult result)
        {
            string templatePath = _settings.TemplatePath;
            if (string.IsNullOrEmpty(templatePath) || !File.Exists(templatePath))
            {
                throw new FileNotFoundException(
                    $"Excel template not found: {templatePath}");
            }

            _logger?.Info($"Loading template: {templatePath}");

            using (var workbook = new XLWorkbook(templatePath))
            {
                // 1. Populate Inspection Report sheet
                WriteInspectionReport(workbook, result);

                // 2. Create and populate Notes sheet
                WriteNotesSheet(workbook, result.Notes);

                // 3. Save
                string outputPath = BuildOutputPath();
                string outputDir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    Directory.CreateDirectory(outputDir);

                workbook.SaveAs(outputPath);
                _logger?.Info($"Workbook saved: {outputPath}");
                return outputPath;
            }
        }

        #region Inspection Report sheet

        private void WriteInspectionReport(XLWorkbook workbook, ExtractionResult result)
        {
            IXLWorksheet ws;
            if (!workbook.TryGetWorksheet(_profile.InspectionReportSheet, out ws))
            {
                throw new InvalidOperationException(
                    $"Template is missing the '{_profile.InspectionReportSheet}' sheet.");
            }

            var characteristics = result.Characteristics;
            int count = characteristics.Count;
            int dataStartRow = _profile.DataStartRow; // typically row 3

            _logger?.Info($"Writing {count} characteristics to Inspection Report starting at row {dataStartRow}.");

            // Determine how many 2-row blocks already exist in the template
            int existingBlocks = CountExistingBlocks(ws, dataStartRow);
            _logger?.Info($"Template has {existingBlocks} existing 2-row blocks.");

            // Auto-expand if needed
            if (count > existingBlocks)
            {
                int blocksToAdd = count - existingBlocks;
                _logger?.Info($"Auto-expanding: adding {blocksToAdd} blocks.");
                ExpandBlocks(ws, dataStartRow, existingBlocks, blocksToAdd);
            }

            // Write each characteristic
            for (int i = 0; i < count; i++)
            {
                var ci = characteristics[i];
                int charRow = dataStartRow + (i * 2);     // characteristic row
                int deviceRow = charRow + 1;               // device row

                // Column A: Num
                ws.Cell(charRow, ColIndex(_profile.Columns.Num)).Value = ci.NumValue ?? "";

                // Column A (device row): "Device"
                ws.Cell(deviceRow, ColIndex(_profile.Columns.Num)).Value = "Device";

                // Column B: Spec (merged across both rows)
                var specCell = ws.Cell(charRow, ColIndex(_profile.Columns.Spec));
                specCell.Value = ci.SpecString ?? "";

                // Merge B(charRow):B(deviceRow)
                var mergeRange = ws.Range(
                    charRow, ColIndex(_profile.Columns.Spec),
                    deviceRow, ColIndex(_profile.Columns.Spec));
                if (!mergeRange.IsMerged())
                    mergeRange.Merge();

                // Column C: Insp. Rate
                ws.Cell(charRow, ColIndex(_profile.Columns.InspRate)).Value = ci.InspectionRate ?? "";
            }

            // Set page header
            SetPageHeader(ws);

            _logger?.Info($"Inspection Report sheet populated with {count} blocks.");
        }

        /// <summary>
        /// Count how many 2-row blocks exist in the template by scanning from dataStartRow
        /// until we hit an empty block (both rows in column A empty).
        /// </summary>
        private int CountExistingBlocks(IXLWorksheet ws, int dataStartRow)
        {
            int blocks = 0;
            int maxScan = 500; // safety limit

            for (int i = 0; i < maxScan; i++)
            {
                int row = dataStartRow + (i * 2);
                // Check if this block has any formatting (borders, merges) or content
                var cellA = ws.Cell(row, 1);
                var cellANext = ws.Cell(row + 1, 1);
                var cellB = ws.Cell(row, 2);

                // A block exists if the spec cell (B) is part of a merge, or if any
                // cell in the block has borders/formatting.
                bool hasMerge = false;
                try
                {
                    var range = ws.Range(row, 2, row + 1, 2);
                    hasMerge = range.IsMerged();
                }
                catch { }

                bool hasBorder = cellA.Style.Border.TopBorder != XLBorderStyleValues.None
                    || cellB.Style.Border.TopBorder != XLBorderStyleValues.None;

                if (hasMerge || hasBorder)
                {
                    blocks++;
                }
                else
                {
                    // No more formatted blocks
                    break;
                }
            }

            return blocks;
        }

        /// <summary>
        /// Add new 2-row blocks by copying style and merges from the last existing block.
        /// </summary>
        private void ExpandBlocks(IXLWorksheet ws, int dataStartRow, int existingBlocks, int blocksToAdd)
        {
            // Find the last existing block to use as a style template
            int lastBlockRow = dataStartRow + ((existingBlocks - 1) * 2);
            if (existingBlocks == 0)
                lastBlockRow = dataStartRow; // use the first data row as template

            // Get the total number of columns with formatting in the template row
            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 3;
            // Ensure at least through sample columns
            int sampleEndCol = ColIndex(_profile.Columns.SampleEnd);
            if (sampleEndCol > lastCol) lastCol = sampleEndCol;

            int insertStart = dataStartRow + (existingBlocks * 2);

            for (int b = 0; b < blocksToAdd; b++)
            {
                int newCharRow = insertStart + (b * 2);
                int newDeviceRow = newCharRow + 1;

                // Copy styles from template block
                for (int col = 1; col <= lastCol; col++)
                {
                    // Characteristic row style
                    ws.Cell(newCharRow, col).Style = ws.Cell(lastBlockRow, col).Style;
                    // Device row style
                    ws.Cell(newDeviceRow, col).Style = ws.Cell(lastBlockRow + 1, col).Style;
                }

                // Set row heights if the template had custom heights
                try
                {
                    ws.Row(newCharRow).Height = ws.Row(lastBlockRow).Height;
                    ws.Row(newDeviceRow).Height = ws.Row(lastBlockRow + 1).Height;
                }
                catch { }

                // Merge the Spec column (B) for this block
                int specCol = ColIndex(_profile.Columns.Spec);
                var mergeRange = ws.Range(newCharRow, specCol, newDeviceRow, specCol);
                if (!mergeRange.IsMerged())
                    mergeRange.Merge();
            }
        }

        private void SetPageHeader(IXLWorksheet ws)
        {
            string partNo = _settings.PartNumber ?? "";
            string rev = _settings.Revision ?? "";
            string job = _settings.JobNumber ?? "";
            string date = _settings.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            ws.PageSetup.Header.Left.AddText($"Part Number: {partNo}  Rev. {rev}");
            ws.PageSetup.Header.Center.AddText($"Job Number: {job}       Date: {date}");
            ws.PageSetup.Header.Right.AddText("Page &P of &N");
        }

        #endregion

        #region Notes sheet

        private void WriteNotesSheet(XLWorkbook workbook, List<NoteRecord> notes)
        {
            // Remove existing Notes sheet if present, then create fresh
            string notesName = _profile.NotesSheet;
            if (workbook.Worksheets.Contains(notesName))
            {
                workbook.Worksheets.Delete(notesName);
            }

            var ws = workbook.Worksheets.Add(notesName);

            // Header row
            ws.Cell(1, 1).Value = "SheetName";
            ws.Cell(1, 2).Value = "ViewName";
            ws.Cell(1, 3).Value = "Zone";
            ws.Cell(1, 4).Value = "NoteID";
            ws.Cell(1, 5).Value = "NoteText";

            // Style header
            var headerRange = ws.Range(1, 1, 1, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;

            // Data rows
            for (int i = 0; i < notes.Count; i++)
            {
                var note = notes[i];
                int row = i + 2; // 1-based, after header

                ws.Cell(row, 1).Value = note.SheetName ?? "";
                ws.Cell(row, 2).Value = note.ViewName ?? "";
                ws.Cell(row, 3).Value = note.Zone ?? "";
                ws.Cell(row, 4).Value = note.NoteID ?? "";
                ws.Cell(row, 5).Value = note.NoteText ?? "";
            }

            // Auto-fit columns
            ws.Columns(1, 5).AdjustToContents();

            _logger?.Info($"Notes sheet created with {notes.Count} rows.");
        }

        #endregion

        #region Helpers

        private string BuildOutputPath()
        {
            string partNo = _settings.PartNumber;
            string rev = _settings.Revision;
            string job = _settings.JobNumber;

            string filename;
            if (!string.IsNullOrEmpty(partNo))
                filename = $"{partNo}-{rev}-{job}_InProcessInspection.xlsx";
            else
                filename = $"{job}_InProcessInspection.xlsx";

            // Sanitize
            foreach (char c in Path.GetInvalidFileNameChars())
                filename = filename.Replace(c, '_');

            return Path.Combine(_settings.OutputFolder, filename);
        }

        /// <summary>
        /// Convert a column letter (e.g. "A", "CE") to a 1-based column index.
        /// </summary>
        internal static int ColIndex(string colLetter)
        {
            if (string.IsNullOrEmpty(colLetter))
                return 1;

            int index = 0;
            foreach (char c in colLetter.ToUpperInvariant())
            {
                index = index * 26 + (c - 'A' + 1);
            }
            return index;
        }

        #endregion
    }
}
