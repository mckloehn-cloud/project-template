using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using MkfsInspectionReportExporter.Config;
using MkfsInspectionReportExporter.Logging;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Extraction
{
    /// <summary>
    /// Extracts all displayed dimensions, GD&amp;T frames, and notes from a SolidWorks drawing.
    /// Each displayed annotation instance is extracted individually (no deduplication).
    /// </summary>
    public sealed class DrawingExtractor
    {
        private readonly DrawingDoc _drawing;
        private readonly ModelDoc2 _modelDoc;
        private readonly ExportLogger _logger;
        private readonly bool _excludeTitleBlockNotes;

        public DrawingExtractor(ModelDoc2 modelDoc, ExportLogger logger, bool excludeTitleBlockNotes)
        {
            _modelDoc = modelDoc ?? throw new ArgumentNullException(nameof(modelDoc));
            _drawing = (DrawingDoc)modelDoc;
            _logger = logger;
            _excludeTitleBlockNotes = excludeTitleBlockNotes;
        }

        /// <summary>
        /// Run the full extraction pass over all sheets and views.
        /// </summary>
        public ExtractionResult Extract()
        {
            var result = new ExtractionResult();

            _logger?.Info($"Starting extraction from: {_modelDoc.GetPathName()}");

            // 0. Configure unit conversion based on the drawing's unit system
            SpecStringBuilder.SetDrawingUnits(_modelDoc);

            // 1. Read custom properties
            result.ResolvedPartNumber = CustomPropertyReader.ResolvePartNumber(
                _modelDoc, out string pnKey, _logger);
            result.PartNumberKeyUsed = pnKey;

            result.ResolvedRevision = CustomPropertyReader.ResolveRevision(
                _modelDoc, out string revKey, _logger);
            result.RevisionKeyUsed = revKey;

            // 2. Iterate sheets
            string[] sheetNames = (string[])_drawing.GetSheetNames();
            if (sheetNames == null || sheetNames.Length == 0)
            {
                _logger?.Warn("Drawing has no sheets.");
                return result;
            }

            string originalSheet = _drawing.GetCurrentSheet()?.GetName();

            for (int sheetIdx = 0; sheetIdx < sheetNames.Length; sheetIdx++)
            {
                string sheetName = sheetNames[sheetIdx];
                bool activated = _drawing.ActivateSheet(sheetName);
                if (!activated)
                {
                    _logger?.Warn($"Could not activate sheet '{sheetName}'.");
                    continue;
                }

                Sheet swSheet = _drawing.GetCurrentSheet();
                var zoneCalc = new DrawingZoneCalculator(swSheet, _logger);

                // Build sheet format annotation names for title block exclusion
                HashSet<string> formatAnnotationNames = null;
                if (_excludeTitleBlockNotes)
                    formatAnnotationNames = GetSheetFormatAnnotationNames(swSheet);

                _logger?.Info($"Processing sheet '{sheetName}' ({sheetIdx + 1}/{sheetNames.Length})");

                // 2a. Extract from views on this sheet
                object[] views = (object[])_drawing.GetViews();
                // GetViews returns an array where each element is an array of View objects
                // for the current sheet. First view in the array is the sheet-level "view".
                if (views != null)
                {
                    // For the current sheet, GetViews returns View[] for all sheets.
                    // We need to iterate the views array for the current sheet.
                    // Actually, IDrawingDoc::GetViews returns a jagged array:
                    // views[sheetIdx] is an object[] of IView for that sheet.
                    object[] sheetViews = null;
                    try
                    {
                        // The views array from GetViews corresponds to all sheets
                        if (sheetIdx < views.Length)
                            sheetViews = views[sheetIdx] as object[];
                    }
                    catch
                    {
                        // Fallback: get first view and traverse
                        sheetViews = null;
                    }

                    if (sheetViews == null)
                    {
                        // Alternative approach: get the first view from the sheet and walk
                        IView firstView = _drawing.GetFirstView();
                        sheetViews = CollectViewsFromSheet(firstView);
                    }

                    if (sheetViews != null)
                    {
                        for (int viewIdx = 0; viewIdx < sheetViews.Length; viewIdx++)
                        {
                            IView view = sheetViews[viewIdx] as IView;
                            if (view == null) continue;

                            string viewName = view.GetName2();
                            bool isSheetView = (viewIdx == 0); // First view is the sheet-level "Drawing View"

                            ExtractDimensionsFromView(view, sheetName, sheetIdx,
                                viewName, viewIdx, zoneCalc, result, isSheetView);

                            ExtractGtolsFromView(view, sheetName, sheetIdx,
                                viewName, viewIdx, zoneCalc, result);

                            ExtractNotesFromView(view, sheetName, viewName,
                                zoneCalc, result, isSheetView, formatAnnotationNames);
                        }
                    }
                }

                // 2b. Also extract sheet-level annotations (not tied to a view)
                ExtractSheetLevelAnnotations(swSheet, sheetName, sheetIdx, zoneCalc, result);
            }

            // Restore original sheet
            if (!string.IsNullOrEmpty(originalSheet))
                _drawing.ActivateSheet(originalSheet);

            // 3. Deterministic sort
            SortCharacteristics(result);

            // 4. Assign instance indexes, Num values, and inspection rates
            int totalCount = result.Characteristics.Count;
            int missingZoneCount = result.Characteristics.Count(c => string.IsNullOrEmpty(c.Zone));
            bool allZonesMissing = (missingZoneCount == totalCount && totalCount > 0);
            bool someZonesMissing = (missingZoneCount > 0 && missingZoneCount < totalCount);

            if (allZonesMissing && IreConfiguration.Instance.ZoneSettings.FallbackToSequential)
            {
                _logger?.Warn(IreConfiguration.Instance.ZoneSettings.SequentialWarningMessage);
                result.Warnings.Add(IreConfiguration.Instance.ZoneSettings.SequentialWarningMessage);
            }
            else if (someZonesMissing)
            {
                string partialMsg = $"Zone resolution failed for {missingZoneCount} of " +
                    $"{totalCount} characteristics; using sequential numbering for those.";
                _logger?.Warn(partialMsg);
                result.Warnings.Add(partialMsg);
            }

            for (int i = 0; i < result.Characteristics.Count; i++)
            {
                var ci = result.Characteristics[i];
                ci.InstanceIndex = i + 1;

                // Num column: use zone when available, sequential fallback otherwise
                if (!string.IsNullOrEmpty(ci.Zone))
                    ci.NumValue = ci.Zone;
                else
                    ci.NumValue = (i + 1).ToString();

                // Inspection rate
                ci.InspectionRate = InspectionRateClassifier.Classify(ci);
            }

            _logger?.Info($"Extraction complete: {result.Characteristics.Count} characteristics, " +
                          $"{result.Notes.Count} notes.");

            return result;
        }

        #region Dimension extraction

        private void ExtractDimensionsFromView(IView view, string sheetName, int sheetOrder,
            string viewName, int viewOrder, DrawingZoneCalculator zoneCalc,
            ExtractionResult result, bool isSheetView)
        {
            try
            {
                object[] annotations = (object[])view.GetAnnotations();
                if (annotations == null) return;

                foreach (object annObj in annotations)
                {
                    Annotation ann = annObj as Annotation;
                    if (ann == null) continue;

                    int annType = ann.GetType();
                    if (annType != (int)swAnnotationType_e.swDisplayDimension)
                        continue;

                    IDisplayDimension dispDim = (IDisplayDimension)ann.GetSpecificAnnotation();
                    if (dispDim == null)
                    {
                        _logger?.Warn($"Null IDisplayDimension for annotation '{ann.GetName()}' in view '{viewName}'.");
                        continue;
                    }

                    Dimension dim = dispDim.GetDimension2(0);
                    IDimensionTolerance tol = null;
                    try
                    {
                        tol = dim?.Tolerance;
                    }
                    catch { }

                    var ci = new CharacteristicInstance
                    {
                        SheetName = sheetName,
                        SheetOrder = sheetOrder,
                        ViewName = viewName,
                        ViewOrder = viewOrder,
                        AnnotationName = ann.GetName() ?? "",
                        AnnotationType = AnnotationType.Dimension,
                    };

                    // Position
                    SetAnnotationPosition(ann, ci, zoneCalc);

                    // Reference / parenthetical detection
                    DetectReferenceAndParenthetical(dispDim, dim, ci);

                    // Spec string
                    ci.SpecString = SpecStringBuilder.BuildForDimension(dispDim, dim, tol, ci);
                    ci.DisplayText = ci.SpecString;

                    result.Characteristics.Add(ci);
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"Error extracting dimensions from view '{viewName}': {ex.Message}", ex);
            }
        }

        private void DetectReferenceAndParenthetical(IDisplayDimension dispDim, Dimension dim,
            CharacteristicInstance ci)
        {
            try
            {
                // Check parenthetical display
                // IDisplayDimension::ShowParenthesis
                bool showParen = false;
                try
                {
                    showParen = dispDim.ShowParenthesis;
                }
                catch { }

                ci.ShowParentheses = showParen;

                // Check for reference dimension
                // A reference dimension in SW may be marked via:
                // - The callout text contains parentheses
                // - The dimension is driven (not driving)
                bool isRef = false;
                try
                {
                    if (dim != null)
                    {
                        // DrivenState: swDimensionDriven = 1 means reference
                        int drivenState = (int)dim.DrivenState;
                        isRef = (drivenState == (int)swDimensionDrivenState_e.swDimensionDriven);
                    }
                }
                catch { }

                // Also check if the callout text itself is parenthesized
                if (!showParen && !isRef)
                {
                    try
                    {
                        string text = dispDim.GetText(
                            (int)swDimensionTextParts_e.swDimensionTextAll);
                        if (!string.IsNullOrEmpty(text))
                        {
                            string trimmed = text.Trim();
                            if (trimmed.StartsWith("(") && trimmed.EndsWith(")"))
                            {
                                showParen = true;
                                ci.ShowParentheses = true;
                            }
                        }
                    }
                    catch { }
                }

                ci.IsReference = isRef;
            }
            catch (Exception)
            {
                // Leave defaults (false)
            }
        }

        #endregion

        #region GD&T extraction

        private void ExtractGtolsFromView(IView view, string sheetName, int sheetOrder,
            string viewName, int viewOrder, DrawingZoneCalculator zoneCalc,
            ExtractionResult result)
        {
            try
            {
                object[] annotations = (object[])view.GetAnnotations();
                if (annotations == null) return;

                foreach (object annObj in annotations)
                {
                    Annotation ann = annObj as Annotation;
                    if (ann == null) continue;

                    int annType = ann.GetType();
                    if (annType != (int)swAnnotationType_e.swGtol)
                        continue;

                    IGtol gtol = (IGtol)ann.GetSpecificAnnotation();
                    if (gtol == null)
                    {
                        _logger?.Warn($"Null IGtol for annotation '{ann.GetName()}' in view '{viewName}'.");
                        continue;
                    }

                    var ci = new CharacteristicInstance
                    {
                        SheetName = sheetName,
                        SheetOrder = sheetOrder,
                        ViewName = viewName,
                        ViewOrder = viewOrder,
                        AnnotationName = ann.GetName() ?? "",
                        AnnotationType = AnnotationType.GdtFrame,
                    };

                    SetAnnotationPosition(ann, ci, zoneCalc);

                    ci.SpecString = SpecStringBuilder.BuildForGtol(gtol, ci, ann);
                    ci.DisplayText = ci.SpecString;

                    result.Characteristics.Add(ci);
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"Error extracting GD&T from view '{viewName}': {ex.Message}", ex);
            }
        }

        #endregion

        #region Notes extraction

        private void ExtractNotesFromView(IView view, string sheetName, string viewName,
            DrawingZoneCalculator zoneCalc, ExtractionResult result, bool isSheetView,
            HashSet<string> formatAnnotationNames = null)
        {
            try
            {
                object[] annotations = (object[])view.GetAnnotations();
                if (annotations == null) return;

                foreach (object annObj in annotations)
                {
                    Annotation ann = annObj as Annotation;
                    if (ann == null) continue;

                    int annType = ann.GetType();
                    if (annType != (int)swAnnotationType_e.swNote)
                        continue;

                    // If excluding title block notes: check against sheet format annotation list
                    if (_excludeTitleBlockNotes && isSheetView)
                    {
                        if (IsSheetFormatAnnotation(ann, formatAnnotationNames))
                            continue;
                    }

                    INote noteObj = (INote)ann.GetSpecificAnnotation();
                    if (noteObj == null) continue;

                    string noteText = noteObj.GetText();
                    if (string.IsNullOrWhiteSpace(noteText)) continue;

                    double[] pos = (double[])ann.GetPosition();
                    string zone = null;
                    if (pos != null && pos.Length >= 2 && zoneCalc.IsValid)
                        zone = zoneCalc.GetZone(pos[0], pos[1]);

                    result.Notes.Add(new NoteRecord
                    {
                        SheetName = sheetName,
                        ViewName = isSheetView ? "Sheet" : viewName,
                        Zone = zone,
                        NoteID = ann.GetName() ?? "",
                        NoteText = noteText,
                    });
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"Error extracting notes from view '{viewName}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Build a set of annotation names that belong to the sheet format (title block)
        /// for the given sheet. Uses ISheet::GetSheetFormatAnnotations when available,
        /// with a name-based heuristic as fallback.
        /// </summary>
        private HashSet<string> GetSheetFormatAnnotationNames(Sheet swSheet)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (swSheet == null) return names;

            try
            {
                // ISheet::GetSheetFormatAnnotations returns the annotations owned by
                // the sheet format (title block).
                object formatAnns = swSheet.GetSheetFormatAnnotations();
                if (formatAnns is object[] annArray)
                {
                    foreach (object annObj in annArray)
                    {
                        var ann = annObj as Annotation;
                        if (ann != null)
                        {
                            string name = ann.GetName();
                            if (!string.IsNullOrEmpty(name))
                                names.Add(name);
                        }
                    }

                    if (names.Count > 0)
                        return names;
                }
            }
            catch
            {
                // API method not available; fall through to heuristic
            }

            // Fallback heuristic: common sheet format annotation name patterns.
            // This is used only when the API method above is unavailable.
            _logger?.Info("Sheet format annotation API unavailable; using name-based heuristic for title block note exclusion.");
            return null; // null signals the caller to use the heuristic
        }

        private bool IsSheetFormatAnnotation(Annotation ann, HashSet<string> formatNames)
        {
            string name = ann.GetName();
            if (string.IsNullOrEmpty(name)) return false;

            // If we have the definitive list from the API, use it
            if (formatNames != null)
                return formatNames.Contains(name);

            // Heuristic fallback
            if (name.StartsWith("Format", StringComparison.OrdinalIgnoreCase))
                return true;
            if (name.Contains("SheetFormat"))
                return true;
            // DetailItem annotations in the sheet view are typically title block fields
            if (name.StartsWith("DetailItem", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        #endregion

        #region Sheet-level annotations

        private void ExtractSheetLevelAnnotations(Sheet swSheet, string sheetName,
            int sheetOrder, DrawingZoneCalculator zoneCalc, ExtractionResult result)
        {
            // Some annotations may be at the sheet level rather than within a specific view.
            // The first view returned by IDrawingDoc::GetFirstView is the "sheet view" that
            // contains these. This is already handled in the view iteration (viewIdx == 0),
            // but this method exists as a hook for any additional sheet-level processing.
        }

        #endregion

        #region Helpers

        private void SetAnnotationPosition(Annotation ann, CharacteristicInstance ci,
            DrawingZoneCalculator zoneCalc)
        {
            try
            {
                double[] pos = (double[])ann.GetPosition();
                if (pos != null && pos.Length >= 2)
                {
                    ci.PositionX = pos[0];
                    ci.PositionY = pos[1];

                    if (zoneCalc.IsValid)
                        ci.Zone = zoneCalc.GetZone(pos[0], pos[1]);
                }
            }
            catch (Exception ex)
            {
                _logger?.Warn($"Could not get position for annotation '{ann.GetName()}': {ex.Message}");
            }
        }

        private object[] CollectViewsFromSheet(IView firstView)
        {
            var views = new List<object>();
            IView current = firstView;
            while (current != null)
            {
                views.Add(current);
                current = current.GetNextView();
            }
            return views.ToArray();
        }

        /// <summary>
        /// Deterministic sort per PRD §13:
        /// Sheet order → View order → Y descending (top-to-bottom) → X ascending (left-to-right)
        /// → AnnotationType priority (Dimension, GdtFrame) → AnnotationName
        /// </summary>
        private void SortCharacteristics(ExtractionResult result)
        {
            result.Characteristics.Sort((a, b) =>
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
                return string.Compare(a.AnnotationName, b.AnnotationName, StringComparison.Ordinal);
            });
        }

        #endregion
    }
}
