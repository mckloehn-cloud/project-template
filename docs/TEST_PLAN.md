# MKFS Inspection Report Exporter — Test Plan

## Scope

This test plan covers the IRE v1 add-in. Tests are divided into two tiers:

- **Tier 1 — Automated unit tests** (run without SolidWorks)
- **Tier 2 — Manual integration tests** (require SolidWorks 2026 + sample drawings)

---

## Tier 1: Automated Unit Tests

These test pure logic extracted from the SolidWorks-dependent classes.
All are xUnit tests in `MkfsInspectionReportExporter.Tests`.

### 1. InspectionRateClassifierTests

| Test | Input | Expected |
|------|-------|----------|
| Dimension, not parenthetical, not reference | `ShowParentheses=false, IsReference=false, Type=Dimension` | `"Level 2"` |
| Dimension, parenthetical | `ShowParentheses=true, Type=Dimension` | `"1st/ Last"` |
| Dimension, reference | `IsReference=true, Type=Dimension` | `"1st/ Last"` |
| Dimension, both parenthetical and reference | `ShowParentheses=true, IsReference=true, Type=Dimension` | `"1st/ Last"` |
| GD&T frame (default) | `Type=GdtFrame` | `"Level 2"` |
| GD&T frame with parenthetical flag (ignored) | `ShowParentheses=true, Type=GdtFrame` | `"Level 2"` |

### 2. DrawingZoneCalculatorTests

Uses the internal test constructor `(width, height, cols, rows)`.

| Test | Sheet | Position (x, y) | Expected Zone |
|------|-------|-----------------|---------------|
| Top-left corner (A-size) | 0.2794×0.2159m, 6×4 | (0.001, 0.215) | `"A1"` |
| Bottom-right corner | 0.2794×0.2159m, 6×4 | (0.278, 0.001) | `"D6"` |
| Center of sheet | 0.2794×0.2159m, 6×4 | (0.14, 0.108) | ~`"B3"` |
| Zone C5 on A-size | 0.2794×0.2159m, 6×4 | (0.198, 0.054) | `"C5"` |
| Clamp negative X | any valid | (-0.1, 0.1) | Column 1 |
| Clamp beyond width | any valid | (10.0, 0.1) | Last column |
| Invalid calculator | null sheet | any | `null` |

### 3. SpecStringBuilderTests

Tests the `FormatValue` internal method and unit configuration.

| Test | Unit | System Value (m) | Expected |
|------|------|-----------------|----------|
| mm conversion | mm (×1000) | 0.025 | `"25.000"` |
| inch conversion | in (×39.37) | 0.0254 | `"1.000"` |
| Large value reduces decimals | mm | 0.15 | `"150.00"` (≥100 → 2 decimals) |
| Zero value | mm | 0.0 | `"0.000"` |
| Negative value | mm | -0.005 | `"-5.000"` |
| Micrometer conversion | μm (×1e6) | 0.000001 | `"1.000"` |

### 4. DeterministicSortTests

Creates `CharacteristicInstance` lists and validates sorting.

| Test | Scenario | Expected Order |
|------|----------|----------------|
| Sort by sheet order | Sheet 0 vs Sheet 1 | Sheet 0 first |
| Sort by view within sheet | Same sheet, view 0 vs view 1 | View 0 first |
| Sort Y descending | Same sheet/view, Y=0.2 vs Y=0.1 | Y=0.2 first (top) |
| Sort X ascending | Same Y, X=0.05 vs X=0.15 | X=0.05 first (left) |
| Annotation type priority | Same position, Dimension vs GdtFrame | Dimension first |
| Annotation name tiebreaker | Same everything, name "A" vs "B" | "A" first |
| Stable with duplicates | Two identical annotations | Original relative order preserved |
| InstanceIndex assignment | After sorting | Sequential 1..N |

### 5. ExportLoggerTests

| Test | Scenario | Expected |
|------|----------|----------|
| Info adds to buffer | Log an Info | `GetFullLog()` contains message |
| Warn adds to Warnings list | Log a Warn | `Warnings.Count == 1` |
| Error adds to Errors list | Log an Error | `Errors.Count == 1` |
| Error with exception | Log Error + Exception | Log contains exception type |
| In-memory only (no file) | No file path | No exception, log works |

### 6. IreConfigurationTests

| Test | Scenario | Expected |
|------|----------|----------|
| Default config loads | No file present | Returns default values |
| Default InProcess profile | Default config | Profile exists with correct sheet names |
| Custom property keys | Default config | Part number keys include "Part Number", "PartNo", etc. |
| Inspection rates | Default config | Default = "Level 2", ParentheticalOrReference = "1st/ Last" |

### 7. FilenameBuildingTests

| Test | Inputs | Expected Filename |
|------|--------|-------------------|
| PDF: full PartNo + Rev + Job | PN="ABC", Rev="A", Job="J1" | `"ABC-A-J1_Drawing.pdf"` |
| PDF: dialog empty, resolved props used | Dialog empty, resolved PN="ABC", Rev="A" | `"ABC-A-J1_Drawing.pdf"` |
| PDF: no PartNo at all | PN=null, Rev=null, Job="J1" | `"{DrawingName}-J1_Drawing.pdf"` |
| PDF: PartNo only, no Rev | PN="ABC", Rev=null, Job="J1" | `"ABC-J1_Drawing.pdf"` |
| Excel: full PartNo | PN="ABC", Rev="A", Job="J1" | `"ABC-A-J1_InProcessInspection.xlsx"` |
| Excel: no PartNo | PN=null, Job="J1" | `"J1_InProcessInspection.xlsx"` |
| ColIndex "A" | "A" | 1 |
| ColIndex "Z" | "Z" | 26 |
| ColIndex "CE" | "CE" | 83 |
| ColIndex empty | "" | 1 |

---

## Tier 2: Manual Integration Tests (SolidWorks Required)

These must be run on a machine with SolidWorks 2026 installed.

### T2.1 Basic Export

1. Open a metric drawing with 10+ dimensions, 2+ GD&T frames, and 3+ notes
2. Run Tools > MKFS > Export Inspection Report
3. Verify:
   - Dialog pre-fills Part Number and Revision from drawing custom properties
   - Excel output has correct number of 2-row blocks
   - Num column shows drawing zone strings
   - Spec column shows readable dimension/tolerance text
   - Notes tab has all non-title-block notes
   - PDF is generated with correct filename

### T2.2 Inch Drawing Units

1. Open an inch-unit drawing
2. Export and verify Spec strings show inch values (not mm)

### T2.3 Parenthetical / Reference Detection

1. Open a drawing with:
   - A driven (reference) dimension
   - A dimension with parentheses display enabled
   - A normal driving dimension
2. Verify:
   - Reference dim → "1st/ Last"
   - Parenthetical dim → "1st/ Last"
   - Normal dim → "Level 2"

### T2.4 Auto-Expand (60+ Characteristics)

1. Open a drawing with 60+ dimensions
2. Export and verify:
   - Excel has enough 2-row blocks for all characteristics
   - Formatting (borders, merges, row heights) is preserved through expansion

### T2.5 Duplicate Preservation

1. Open a drawing where the same dimension value appears in multiple views
2. Export and verify all instances appear (no deduplication)

### T2.6 Determinism

1. Export the same drawing twice to different folders
2. Compare the Excel files (cell values, not timestamps)
3. Verify identical ordering and content

### T2.7 Title Block Note Exclusion

1. Open a drawing with title block notes and user-placed notes
2. Export with "Include title block notes" OFF → only user notes in Notes tab
3. Export with "Include title block notes" ON → all notes appear

### T2.8 Zone Fallback

1. If possible, find a drawing where zone calculation fails
2. Verify sequential numbering is used and warning appears in log

### T2.9 PDF Naming Fallback

1. Export from a drawing where Part Number custom property is missing
2. Verify PDF uses `{DrawingFileName}-{Job}_Drawing.pdf`

### T2.10 GD&T Display Text

1. Open a drawing with GD&T frames (position, flatness, profile, etc.)
2. Verify Spec strings use the displayed frame text rather than token assembly
