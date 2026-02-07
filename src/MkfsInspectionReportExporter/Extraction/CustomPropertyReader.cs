using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using MkfsInspectionReportExporter.Config;
using MkfsInspectionReportExporter.Logging;

namespace MkfsInspectionReportExporter.Extraction
{
    /// <summary>
    /// Reads custom properties from a SolidWorks drawing document using configurable
    /// candidate key lists. Returns the first non-empty resolved value.
    /// </summary>
    public static class CustomPropertyReader
    {
        /// <summary>
        /// Resolve a property value by trying each candidate key in order.
        /// </summary>
        /// <param name="doc">The SolidWorks ModelDoc2 (must be a drawing).</param>
        /// <param name="candidateKeys">Ordered list of property names to try.</param>
        /// <param name="keyUsed">The key that matched (null if none matched).</param>
        /// <param name="logger">Optional logger.</param>
        /// <returns>The first non-empty resolved value, or null.</returns>
        public static string Resolve(ModelDoc2 doc, IReadOnlyList<string> candidateKeys,
            out string keyUsed, ExportLogger logger = null)
        {
            keyUsed = null;
            if (doc == null || candidateKeys == null || candidateKeys.Count == 0)
                return null;

            CustomPropertyManager cpm = doc.Extension.CustomPropertyManager[""];
            if (cpm == null)
            {
                logger?.Warn("CustomPropertyManager not available on drawing document.");
                return null;
            }

            foreach (string key in candidateKeys)
            {
                string valOut = null;
                string resolvedOut = null;
                bool wasResolved = false;

                try
                {
                    int result = cpm.Get6(key, false, out valOut, out resolvedOut,
                        out wasResolved, out _);

                    string value = !string.IsNullOrWhiteSpace(resolvedOut)
                        ? resolvedOut.Trim()
                        : (!string.IsNullOrWhiteSpace(valOut) ? valOut.Trim() : null);

                    if (!string.IsNullOrEmpty(value))
                    {
                        keyUsed = key;
                        logger?.Info($"Resolved property '{key}' = \"{value}\"");
                        return value;
                    }
                }
                catch (Exception ex)
                {
                    logger?.Warn($"Error reading property '{key}': {ex.Message}");
                }
            }

            logger?.Info($"No custom property matched from candidates: [{string.Join(", ", candidateKeys)}]");
            return null;
        }

        /// <summary>
        /// Convenience: resolve Part Number using configured candidate keys.
        /// </summary>
        public static string ResolvePartNumber(ModelDoc2 doc, out string keyUsed, ExportLogger logger = null)
        {
            var keys = IreConfiguration.Instance.CustomPropertyKeys.PartNumber;
            return Resolve(doc, keys, out keyUsed, logger);
        }

        /// <summary>
        /// Convenience: resolve Revision using configured candidate keys.
        /// </summary>
        public static string ResolveRevision(ModelDoc2 doc, out string keyUsed, ExportLogger logger = null)
        {
            var keys = IreConfiguration.Instance.CustomPropertyKeys.Revision;
            return Resolve(doc, keys, out keyUsed, logger);
        }
    }
}
