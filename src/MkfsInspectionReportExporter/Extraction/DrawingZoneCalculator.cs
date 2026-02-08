using System;
using SolidWorks.Interop.sldworks;
using MkfsInspectionReportExporter.Logging;

namespace MkfsInspectionReportExporter.Extraction
{
    /// <summary>
    /// Computes the drawing zone string (e.g. "C5") for a given (x, y) position
    /// on a SolidWorks drawing sheet. Zones are defined by the sheet's border
    /// subdivisions (columns = numbers left-to-right, rows = letters top-to-bottom).
    /// </summary>
    public sealed class DrawingZoneCalculator
    {
        private readonly double _sheetWidth;
        private readonly double _sheetHeight;
        private readonly int _numColumns;
        private readonly int _numRows;
        private readonly double _colWidth;
        private readonly double _rowHeight;
        private readonly bool _valid;
        private readonly bool _usingHeuristicGrid;

        /// <summary>True if the zone grid was determined by paper-size heuristic rather than API data.</summary>
        public bool IsUsingHeuristicGrid => _usingHeuristicGrid;

        /// <summary>
        /// Initialise from a SolidWorks Sheet object.
        /// </summary>
        /// <param name="swSheet">The active drawing sheet.</param>
        /// <param name="logger">Optional logger for diagnostics.</param>
        public DrawingZoneCalculator(Sheet swSheet, ExportLogger logger = null)
        {
            _valid = false;

            if (swSheet == null)
            {
                logger?.Warn("DrawingZoneCalculator: Sheet is null.");
                return;
            }

            try
            {
                // GetProperties returns: [0]=paperSize, [1]=templateIn, [2]=scale1, [3]=scale2,
                // [4]=firstAngle, [5]=width, [6]=height
                double[] props = (double[])swSheet.GetProperties2();
                if (props == null || props.Length < 7)
                {
                    logger?.Warn("DrawingZoneCalculator: Could not read sheet properties.");
                    return;
                }

                _sheetWidth = props[5];   // meters
                _sheetHeight = props[6];

                if (_sheetWidth <= 0 || _sheetHeight <= 0)
                {
                    logger?.Warn($"DrawingZoneCalculator: Invalid sheet size {_sheetWidth}x{_sheetHeight}.");
                    return;
                }

                // Try to get zone column/row counts from the sheet's zone settings.
                // Sheet.GetSheetZones is available in SW 2020+; if missing fallback to defaults.
                int zoneColumns = 0;
                int zoneRows = 0;

                try
                {
                    // ISheet::NumberOfZoneColumns / NumberOfZoneRows (SW 2026 API)
                    object sheetObj = swSheet;
                    var sheetType = sheetObj.GetType();

                    var colProp = sheetType.GetProperty("NumberOfZoneColumns");
                    var rowProp = sheetType.GetProperty("NumberOfZoneRows");

                    if (colProp != null && rowProp != null)
                    {
                        zoneColumns = (int)colProp.GetValue(sheetObj);
                        zoneRows = (int)rowProp.GetValue(sheetObj);
                    }
                }
                catch
                {
                    // Reflection-based access failed; use standard defaults.
                }

                // If the API didn't return zone info, use standard drawing zone conventions
                // based on ASME Y14.1 / ISO 5457.
                if (zoneColumns <= 0 || zoneRows <= 0)
                {
                    // Standard zone counts by paper size (approximate heuristics).
                    // A-size (11x8.5in => 0.2794 x 0.2159 m): 6 cols x 4 rows
                    // B-size: 8 cols x 5 rows
                    // C-size: 10 cols x 7 rows
                    // D-size: 12 cols x 8 rows
                    double widthInches = _sheetWidth * 39.3701;
                    double heightInches = _sheetHeight * 39.3701;

                    if (widthInches <= 12)       { zoneColumns = 6;  zoneRows = 4; }
                    else if (widthInches <= 18)  { zoneColumns = 8;  zoneRows = 5; }
                    else if (widthInches <= 24)  { zoneColumns = 10; zoneRows = 7; }
                    else                         { zoneColumns = 12; zoneRows = 8; }

                    logger?.Warn($"DrawingZoneCalculator: Zone API properties not available; " +
                                 $"using heuristic grid {zoneColumns}x{zoneRows} " +
                                 $"for sheet size {widthInches:F1}\"x{heightInches:F1}\". " +
                                 $"Zone strings may be inaccurate for custom zone schemes.");
                    _usingHeuristicGrid = true;
                }

                _numColumns = zoneColumns;
                _numRows = zoneRows;
                _colWidth = _sheetWidth / _numColumns;
                _rowHeight = _sheetHeight / _numRows;
                _valid = true;
            }
            catch (Exception ex)
            {
                logger?.Warn($"DrawingZoneCalculator init failed: {ex.Message}");
            }
        }

        /// <summary>True if zone calculations can be performed.</summary>
        public bool IsValid => _valid;

        /// <summary>
        /// Internal constructor for unit testing — directly specify sheet dimensions and zone grid.
        /// </summary>
        internal DrawingZoneCalculator(double sheetWidth, double sheetHeight,
            int numColumns, int numRows)
        {
            _sheetWidth = sheetWidth;
            _sheetHeight = sheetHeight;
            _numColumns = numColumns;
            _numRows = numRows;
            _colWidth = sheetWidth / numColumns;
            _rowHeight = sheetHeight / numRows;
            _valid = (sheetWidth > 0 && sheetHeight > 0 && numColumns > 0 && numRows > 0);
            _usingHeuristicGrid = false;
        }

        /// <summary>
        /// Compute the zone string for a point in drawing coordinates.
        /// </summary>
        /// <param name="x">X position in drawing units (meters from left).</param>
        /// <param name="y">Y position in drawing units (meters from bottom).</param>
        /// <returns>Zone string like "C5", or null if out of bounds / invalid.</returns>
        public string GetZone(double x, double y)
        {
            if (!_valid) return null;

            // Clamp to sheet bounds
            double cx = Math.Max(0, Math.Min(x, _sheetWidth - 1e-9));
            double cy = Math.Max(0, Math.Min(y, _sheetHeight - 1e-9));

            // Column index (1-based, left to right)
            int col = (int)(cx / _colWidth) + 1;
            col = Math.Max(1, Math.Min(col, _numColumns));

            // Row index (letter, top to bottom; y=0 is bottom in SW drawing coords)
            // Row 'A' is the topmost. So higher y → lower row letter index.
            int rowIdx = (int)((_sheetHeight - cy) / _rowHeight);
            rowIdx = Math.Max(0, Math.Min(rowIdx, _numRows - 1));

            char rowLetter = (char)('A' + rowIdx);

            return $"{rowLetter}{col}";
        }
    }
}
