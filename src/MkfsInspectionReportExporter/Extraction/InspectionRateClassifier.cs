using MkfsInspectionReportExporter.Config;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.Extraction
{
    /// <summary>
    /// Determines the inspection rate for a characteristic instance.
    /// Rules (v1):
    ///   - Parenthetical OR reference dimension → "1st/ Last"
    ///   - Otherwise → "Level 2"
    /// </summary>
    public static class InspectionRateClassifier
    {
        public static string Classify(CharacteristicInstance ci)
        {
            var rates = IreConfiguration.Instance.InspectionRates;

            if (ci.AnnotationType == AnnotationType.Dimension)
            {
                if (ci.ShowParentheses || ci.IsReference)
                    return rates.ParentheticalOrReference; // "1st/ Last"
            }

            // GD&T frames default to Level 2 in v1.
            return rates.Default; // "Level 2"
        }
    }
}
