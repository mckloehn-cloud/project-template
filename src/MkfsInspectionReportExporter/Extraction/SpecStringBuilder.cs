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
        /// </summary>
        public static string BuildForGtol(IGtol gtol, CharacteristicInstance ci)
        {
            if (gtol == null) return "";

            var sb = new StringBuilder();
            try
            {
                // GetTextAtIndex returns the text items of the frame.
                // Frame items: symbol | tolerance | datum references
                var tokens = new List<string>();

                // Get the frame text items from the Gtol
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

                // Get tolerance values
                object tolValues = gtol.GetFrameValues();
                if (tolValues is double[] vals)
                {
                    foreach (double v in vals)
                    {
                        if (Math.Abs(v) > 1e-12)
                            tokens.Add(FormatDimValue(v));
                    }
                }

                // Get datum references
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

                // Flatten to readable string
                if (tokens.Count > 0)
                    sb.Append(string.Join(" | ", tokens));
            }
            catch
            {
                sb.Append("[GD&T frame]");
            }

            return sb.Length > 0 ? sb.ToString() : "[GD&T frame]";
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

            string nomStr = FormatDimValue(nominal);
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
                        sb.Append($" +{FormatTolValue(maxVal)}/{FormatTolValue(minVal)}");
                        break;

                    case swTolType_e.swTolSYMMETRIC:
                        double symVal = tol.GetMaxValue();
                        ci.ToleranceMax = symVal;
                        ci.ToleranceMin = -symVal;
                        sb.Append($" \u00B1{FormatTolValue(symVal)}"); // ±
                        break;

                    case swTolType_e.swTolMIN:
                        double minOnly = tol.GetMinValue();
                        ci.ToleranceMin = minOnly;
                        sb.Append($" MIN {FormatTolValue(minOnly)}");
                        break;

                    case swTolType_e.swTolMAX:
                        double maxOnly = tol.GetMaxValue();
                        ci.ToleranceMax = maxOnly;
                        sb.Append($" MAX {FormatTolValue(maxOnly)}");
                        break;

                    case swTolType_e.swTolLIMIT:
                        double limMax = tol.GetMaxValue();
                        double limMin = tol.GetMinValue();
                        ci.ToleranceMax = limMax;
                        ci.ToleranceMin = limMin;
                        sb.Clear();
                        sb.Append(prefix);
                        sb.Append($"{FormatDimValue(nominal + limMax)} - {FormatDimValue(nominal + limMin)}");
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

        private static string FormatDimValue(double meters)
        {
            // Convert from meters to mm for display (typical for metric drawings)
            // For inch drawings, the value would need different treatment.
            // We'll present the raw system-unit value formatted, since the callout
            // text path is preferred anyway.
            double mm = meters * 1000.0;
            if (Math.Abs(mm) < 100)
                return mm.ToString("F3", CultureInfo.InvariantCulture);
            return mm.ToString("F2", CultureInfo.InvariantCulture);
        }

        private static string FormatTolValue(double meters)
        {
            double mm = meters * 1000.0;
            return mm.ToString("F3", CultureInfo.InvariantCulture);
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
