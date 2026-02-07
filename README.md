# MKFS Inspection Report Exporter (IRE)

SolidWorks 2026 COM Add-In that exports inspection report data from `.SLDDRW` drawings.

## Features (v1)

- **One-click export** from an active SolidWorks Drawing
- Extracts all displayed dimensions, tolerances, and GD&T frames
- Populates an Excel inspection template (2-row-per-feature format)
- Extracts drawing notes into a dedicated Notes tab
- Exports a PDF of the drawing (all sheets)
- Drawing zone computation for the Num column
- Configurable inspection rate rules (parenthetical/reference → "1st/ Last", else "Level 2")
- Reads Part Number and Revision from drawing custom properties (configurable key lists)
- Deterministic ordering — running twice yields identical output
- Preserves duplicate annotations (no deduplication)

## Project Structure

```
src/MkfsInspectionReportExporter/
├── Config/                  # Configuration system (JSON profiles, custom property keys)
│   ├── IreConfiguration.cs
│   └── default-config.json
├── Excel/                   # Excel workbook writer
│   └── InspectionReportWriter.cs
├── Extraction/              # SolidWorks data extraction
│   ├── CustomPropertyReader.cs
│   ├── DrawingExtractor.cs
│   ├── DrawingZoneCalculator.cs
│   ├── InspectionRateClassifier.cs
│   └── SpecStringBuilder.cs
├── Logging/                 # Export session logger
│   └── ExportLogger.cs
├── Models/                  # Data models
│   ├── CharacteristicInstance.cs
│   ├── ExportSettings.cs
│   ├── ExtractionResult.cs
│   └── NoteRecord.cs
├── Pdf/                     # PDF export
│   └── PdfExporter.cs
├── Properties/
│   └── AssemblyInfo.cs
├── UI/                      # WinForms export dialog
│   └── ExportDialog.cs
├── ExportOrchestrator.cs    # Main workflow coordinator
└── SwAddin.cs               # COM Add-In entry point
```

## Prerequisites

- **SolidWorks 2026** with API/SDK installed
- **.NET Framework 4.8**
- **Visual Studio 2022** (v17.x)
- SolidWorks interop assemblies (referenced from standard install path)

## Build

1. Open `MkfsInspectionReportExporter.sln` in Visual Studio 2022
2. Ensure SolidWorks interop DLL paths in the `.csproj` match your installation
3. Build in **x64** configuration
4. Register the add-in: `regasm /codebase MkfsInspectionReportExporter.dll`

## Usage

1. Open a SolidWorks Drawing (`.SLDDRW`)
2. Go to **Tools → MKFS → Export Inspection Report**
3. Fill in the export dialog:
   - **Output Folder** (required)
   - **Job Number** (required)
   - Part Number and Revision are auto-filled from drawing custom properties
   - Select the Excel template file
4. Click **Export**

### Outputs

| File | Description |
|------|-------------|
| `{PartNo}-{Rev}-{Job}_InProcessInspection.xlsx` | Filled inspection template |
| `{PartNo}-{Rev}-{Job}_Drawing.pdf` | Drawing PDF (all sheets) |
| `{Job}_debug_extract.json` | Debug JSON dump (for troubleshooting) |
| `IRE_Export_{timestamp}.log` | Export session log |

## Configuration

Edit `Config/default-config.json` to customize:

- **Template profiles** — sheet names, column mappings, data start row
- **Custom property keys** — candidate key names for Part Number / Revision lookup
- **Inspection rates** — labels for parenthetical/reference vs. default
- **Zone settings** — fallback behavior when zones are unavailable
- **Extraction options** — toggle title block note exclusion

## Excel Template Layout

The "Inspection Report" sheet uses a 2-row-per-feature format:

| Row | Col A (Num) | Col B (Spec.) | Col C (Insp. Rate) | Col D..CE (Samples) |
|-----|-------------|---------------|---------------------|---------------------|
| r   | Zone string | Spec text     | Level 2 / 1st Last  | (measurement cells)  |
| r+1 | "Device"    | ↑ (merged)    |                     | (device cells)       |

Column B is merged across both rows for each feature. The template auto-expands when characteristics exceed existing blocks.

## v2 Roadmap

- Automatic balloon generation
- Ballooned PDF export
- Num column format: `{BalloonNumber} ({Zone})`
