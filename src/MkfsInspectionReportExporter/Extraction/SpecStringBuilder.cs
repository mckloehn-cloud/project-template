using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Extraction
{
    /// <summary>
    /// Builds the "Spec." string for a characteristic from its SolidWorks dimension
    /// or GD&amp;T data. Priority: as-displayed callout text first; then structured values.
    /// </summary>
    public static class SpecStringBuilder
    {
        // Unit conversion factor from system units (meters) to display units.
        // Default to mm (×1000); overridden per-drawing via SetDrawingUnits.
        private static double _defaultUnitConversion = 1000.0; // meters → mm
        private static string _defaultUnitSuffix = ""; // no suffix by default
        private static int _defaultDecimalPlaces = 3;

        /// <summary>
        /// Configure the unit conversion for the current drawing.
        /// Call this once before extraction begins.
        /// </summary>
        /// <param name="modelDoc">The active drawing document.</param>
        public static void SetDrawingUnits(ModelDoc2 modelDoc)
        {
            if (modelDoc == null) return;

            try
            {
                // ModelDoc2::GetUnits returns unit system info
                // [0]=length unit, [1]=angle unit, [2]=length decimal places,
                // [3]=angle decimal places
                // swLengthUnit_e: 0=mm, 1=cm, 2=m, 3=in, 4=ft, 5=ft-in, 6=um
                int[] units = (int[])modelDoc.GetUnits();
                if (units != null && units.Length >= 3)
                {
                    int lengthUnit = units[0];
                    _defaultDecimalPlaces = units[2];

                    switch (lengthUnit)
                    {
                        case 0: // mm
                            _defaultUnitConversion = 1000.0;
                            _defaultUnitSuffix = "";
                            break;
                        case 1: // cm
                            _defaultUnitConversion = 100.0;
                            _defaultUnitSuffix = "";
                            break;
                        case 2: // m
                            _defaultUnitConversion = 1.0;
                            _defaultUnitSuffix = "";
                            break;
                        case 3: // inches
                            _defaultUnitConversion = 39.3700787402;
                            _defaultUnitSuffix = "";
                            break;
                        case 4: // feet
                            _defaultUnitConversion = 3.28084;
                            _defaultUnitSuffix = "";
                            break;
                        case 6: // micrometers
                            _defaultUnitConversion = 1e6;
                            _defaultUnitSuffix = "";
                            break;
                        default:
                            _defaultUnitConversion = 1000.0; // fallback to mm
                            break;
                    }
                }
            }
            catch
            {
                // Keep defaults (mm)
            }
        }

        /// <summary>
        /// Build spec string for a dimension instance.
        /// </summary>
        public static string BuildForDimension(IDisplayDimension dispDim, Dimension dim,
            IDimensionTolerance tol, CharacteristicInstance ci)
        {
            // Try as-displayed callout text first
            string callout = TryGetCalloutText(dispDim);
            if (!string.IsNullOrWhiteSpace(callout))
                return callout.Trim();

            // Build from structured values
            return BuildStructuredDimSpec(dim, tol, ci);
        }

        /// <summary>
        /// Build spec string for a GD&amp;T frame.
        /// Prefers as-displayed annotation text; falls back to structured token assembly.
        /// </summary>
        public static string BuildForGtol(IGtol gtol, CharacteristicInstance ci,
            Annotation annotation = null)
        {
            if (gtol == null) return "";

            // Try as-displayed text from the parent annotation first
            string displayText = TryGetGtolDisplayText(gtol, annotation);
            if (!string.IsNullOrWhiteSpace(displayText))
            {
                // Still populate tokens for structured data (v2 needs them)
                PopulateGtolTokens(gtol, ci);
                return displayText.Trim();
            }

            // Fallback: build from structured frame data
            var sb = new StringBuilder();
            try
            {
                var tokens = new List<string>();

                object frameItems = gtol.GetFrameSymbols2();
                if (frameItems is short[] symbols)
                {
                    foreach (short sym in symbols)
                    {
                        string symText = GtolSymbolToString(sym);
                        if (!string.IsNullOrEmpty(symText))
                            tokens.Add(symText);
                    }
                }

                object tolValues = gtol.GetFrameValues();
                if (tolValues is double[] vals)
                {
                    foreach (double v in vals)
                    {
                        if (Math.Abs(v) > 1e-12)
                            tokens.Add(FormatValue(v, _defaultUnitConversion));
                    }
                }

                for (int i = 0; i < 3; i++)
                {
                    try
                    {
                        string datum = gtol.GetFrameDatums(i);
                        if (!string.IsNullOrWhiteSpace(datum))
                            tokens.Add(datum.Trim());
                    }
                    catch { }
                }

                ci.GtolFrameTokens = tokens.ToArray();

                if (tokens.Count > 0)
                    sb.Append(string.Join(" | ", tokens));
            }
            catch
            {
                sb.Append("[GD&T frame]");
            }

            return sb.Length > 0 ? sb.ToString() : "[GD&T frame]";
        }

        private static string TryGetGtolDisplayText(IGtol gtol, Annotation annotation)
        {
            // Method 1: Try IAnnotation::GetText on the parent annotation
            if (annotation != null)
            {
                try
                {
                    // Some SW versions expose text via the annotation object
                    var annType = annotation.GetType();
                    var getText = annType.GetMethod("GetText");
                    if (getText != null)
                    {
                        object textResult = getText.Invoke(annotation, null);
                        if (textResult is string text && !string.IsNullOrWhiteSpace(text))
                            return text;
                    }
                }
                catch { }
            }

            // Method 2: Try IGtol::GetTextAll (available in newer SW APIs)
            try
            {
                var gtolType = gtol.GetType();
                var getTextAll = gtolType.GetMethod("GetTextAll");
                if (getTextAll != null)
                {
                    object textResult = getTextAll.Invoke(gtol, null);
                    if (textResult is string text && !string.IsNullOrWhiteSpace(text))
                        return text;
                }
            }
            catch { }

            return null;
        }

        private static void PopulateGtolTokens(IGtol gtol, CharacteristicInstance ci)
        {
            try
            {
                var tokens = new List<string>();

                object frameItems = gtol.GetFrameSymbols2();
                if (frameItems is short[] symbols)
                {
                    foreach (short sym in symbols)
                    {
                        string symText = GtolSymbolToString(sym);
                        if (!string.IsNullOrEmpty(symText))
                            tokens.Add(symText);
                    }
                }

                for (int i = 0; i < 3; i++)
                {
                    try
                    {
                        string datum = gtol.GetFrameDatums(i);
                        if (!string.IsNullOrWhiteSpace(datum))
                            tokens.Add(datum.Trim());
                    }
                    catch { }
                }

                ci.GtolFrameTokens = tokens.ToArray();
            }
            catch { }
        }

        private static string TryGetCalloutText(IDisplayDimension dispDim)
        {
            if (dispDim == null) return null;

            try
            {
                // IDisplayDimension::GetText returns the displayed callout text
                string text = dispDim.GetText((int)swDimensionTextParts_e.swDimensionTextAll);
                return text;
            }
            catch
            {
                return null;
            }
        }

        private static string BuildStructuredDimSpec(Dimension dim, IDimensionTolerance tol,
            CharacteristicInstance ci)
        {
            var sb = new StringBuilder();

            if (dim == null) return "";

            double nominal = dim.GetSystemValue3(
                (int)swInConfigurationOpts_e.swThisConfiguration, null)[0];
            ci.NominalValue = nominal;

            // Prefix symbol based on dimension type
            int dimType = dim.Type2;
            string prefix = "";
            if (dimType == (int)swDimensionType_e.swDimensionTypeDiameter)
                prefix = "\u2300"; // ⌀
            else if (dimType == (int)swDimensionType_e.swDimensionTypeRadial)
                prefix = "R";

            string nomStr = FormatValue(nominal, _defaultUnitConversion);
            sb.Append(prefix);
            sb.Append(nomStr);

            // Tolerance
            if (tol != null)
            {
                int tolType = tol.Type;
                ci.ToleranceType = ((swTolType_e)tolType).ToString();

                switch ((swTolType_e)tolType)
                {
                    case swTolType_e.swTolNONE:
                        break;

                    case swTolType_e.swTolBILATERAL:
                        double maxVal = tol.GetMaxValue();
                        double minVal = tol.GetMinValue();
                        ci.ToleranceMax = maxVal;
                        ci.ToleranceMin = minVal;
                        sb.Append($" +{FormatValue(maxVal, _defaultUnitConversion)}/{FormatValue(minVal, _defaultUnitConversion)}");
                        break;

                    case swTolType_e.swTolSYMMETRIC:
                        double symVal = tol.GetMaxValue();
                        ci.ToleranceMax = symVal;
                        ci.ToleranceMin = -symVal;
                        sb.Append($" \u00B1{FormatValue(symVal, _defaultUnitConversion)}"); // ±
                        break;

                    case swTolType_e.swTolMIN:
                        double minOnly = tol.GetMinValue();
                        ci.ToleranceMin = minOnly;
                        sb.Append($" MIN {FormatValue(minOnly, _defaultUnitConversion)}");
                        break;

                    case swTolType_e.swTolMAX:
                        double maxOnly = tol.GetMaxValue();
                        ci.ToleranceMax = maxOnly;
                        sb.Append($" MAX {FormatValue(maxOnly, _defaultUnitConversion)}");
                        break;

                    case swTolType_e.swTolLIMIT:
                        double limMax = tol.GetMaxValue();
                        double limMin = tol.GetMinValue();
                        ci.ToleranceMax = limMax;
                        ci.ToleranceMin = limMin;
                        sb.Clear();
                        sb.Append(prefix);
                        sb.Append($"{FormatValue(nominal + limMax, _defaultUnitConversion)} - {FormatValue(nominal + limMin, _defaultUnitConversion)}");
                        break;

                    case swTolType_e.swTolBASIC:
                        // Basic dimension - boxed
                        sb.Insert(0, "[");
                        sb.Append("]");
                        break;

                    default:
                        break;
                }
            }

            // Parenthetical / reference
            if (ci.ShowParentheses)
            {
                sb.Insert(0, "(");
                sb.Append(")");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Configure units directly for testing without a ModelDoc2 instance.
        /// </summary>
        internal static void SetUnitsForTesting(double unitConversion, int decimalPlaces)
        {
            _defaultUnitConversion = unitConversion;
            _defaultDecimalPlaces = decimalPlaces;
        }

        /// <summary>
        /// Format a system-unit value (meters) into drawing units using the
        /// configured conversion factor and decimal places.
        /// </summary>
        internal static string FormatValue(double systemValue, double unitConversion)
        {
            double displayValue = systemValue * unitConversion;
            int decimals = _defaultDecimalPlaces;

            // Use fewer decimals for large values
            if (Math.Abs(displayValue) >= 100 && decimals > 2)
                decimals = 2;

            string fmt = "F" + decimals;
            return displayValue.ToString(fmt, CultureInfo.InvariantCulture);
        }

        private static string GtolSymbolToString(short symbol)
        {
            // Map swGtolSymbol_e values to readable abbreviations
            switch (symbol)
            {
                case 0: return null; // None
                case 1: return "\u23E5"; // Flatness ⏥
                case 2: return "\u2225"; // Parallelism ∥
                case 3: return "\u27C2"; // Perpendicularity ⟂
                case 4: return "\u2220"; // Angularity ∠
                case 5: return "\u2312"; // Profile of a line (arc)
                case 6: return "\u2313"; // Profile of a surface
                case 7: return "\u25CB"; // Circularity ○
                case 8: return "\u232D"; // Cylindricity ⌭
                case 9: return "\u2197"; // Circular runout ↗
                case 10: return "\u2197\u2197"; // Total runout
                case 11: return "\u2316"; // Position ⌖
                case 12: return "\u25CE"; // Concentricity ◎
                case 13: return "\u232F"; // Symmetry
                case 14: return "\u2014"; // Straightness —
                default: return $"[sym{symbol}]";
            }
        }
    }
}
