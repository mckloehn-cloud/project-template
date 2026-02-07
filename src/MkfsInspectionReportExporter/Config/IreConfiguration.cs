using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace MkfsInspectionReportExporter.Config
{
    /// <summary>
    /// Root configuration for the Inspection Report Exporter.
    /// Loaded from default-config.json alongside the assembly.
    /// </summary>
    public sealed class IreConfiguration
    {
        [JsonProperty("templateProfiles")]
        public Dictionary<string, TemplateProfile> TemplateProfiles { get; set; }
            = new Dictionary<string, TemplateProfile>(StringComparer.OrdinalIgnoreCase);

        [JsonProperty("customPropertyKeys")]
        public CustomPropertyKeysConfig CustomPropertyKeys { get; set; } = new CustomPropertyKeysConfig();

        [JsonProperty("inspectionRates")]
        public InspectionRatesConfig InspectionRates { get; set; } = new InspectionRatesConfig();

        [JsonProperty("zoneSettings")]
        public ZoneSettingsConfig ZoneSettings { get; set; } = new ZoneSettingsConfig();

        [JsonProperty("pdfExport")]
        public PdfExportConfig PdfExport { get; set; } = new PdfExportConfig();

        [JsonProperty("extraction")]
        public ExtractionConfig Extraction { get; set; } = new ExtractionConfig();

        // ----- static loader -----

        private static readonly object _lock = new object();
        private static IreConfiguration _instance;

        public static IreConfiguration Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                            _instance = Load();
                    }
                }
                return _instance;
            }
        }

        public static IreConfiguration Load()
        {
            string dir = Path.GetDirectoryName(typeof(IreConfiguration).Assembly.Location) ?? ".";
            string path = Path.Combine(dir, "Config", "default-config.json");

            if (!File.Exists(path))
            {
                // Try next to assembly directly
                path = Path.Combine(dir, "default-config.json");
            }

            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var cfg = JsonConvert.DeserializeObject<IreConfiguration>(json);
                return cfg ?? new IreConfiguration();
            }

            return new IreConfiguration();
        }

        /// <summary>
        /// Reload configuration (e.g. after user edits the file).
        /// </summary>
        public static void Reload()
        {
            lock (_lock)
            {
                _instance = Load();
            }
        }
    }

    public sealed class TemplateProfile
    {
        [JsonProperty("displayName")]
        public string DisplayName { get; set; } = "In Process Inspection";

        [JsonProperty("templateFileName")]
        public string TemplateFileName { get; set; } = "In Process Inspection Template.xlsx";

        [JsonProperty("inspectionReportSheet")]
        public string InspectionReportSheet { get; set; } = "Inspection Report";

        [JsonProperty("guidelinesSheet")]
        public string GuidelinesSheet { get; set; } = "Guidelines";

        [JsonProperty("notesSheet")]
        public string NotesSheet { get; set; } = "Notes";

        [JsonProperty("headerRow")]
        public int HeaderRow { get; set; } = 1;

        [JsonProperty("dataStartRow")]
        public int DataStartRow { get; set; } = 3;

        [JsonProperty("columns")]
        public ColumnMapping Columns { get; set; } = new ColumnMapping();

        [JsonProperty("maxSampleColumns")]
        public int MaxSampleColumns { get; set; } = 80;
    }

    public sealed class ColumnMapping
    {
        [JsonProperty("num")]
        public string Num { get; set; } = "A";

        [JsonProperty("spec")]
        public string Spec { get; set; } = "B";

        [JsonProperty("inspRate")]
        public string InspRate { get; set; } = "C";

        [JsonProperty("sampleStart")]
        public string SampleStart { get; set; } = "D";

        [JsonProperty("sampleEnd")]
        public string SampleEnd { get; set; } = "CE";
    }

    public sealed class CustomPropertyKeysConfig
    {
        [JsonProperty("partNumber")]
        public List<string> PartNumber { get; set; } = new List<string>
            { "Part Number", "PartNo", "PARTNO", "PN", "Number" };

        [JsonProperty("revision")]
        public List<string> Revision { get; set; } = new List<string>
            { "Revision", "Rev", "REV", "Revision Number" };
    }

    public sealed class InspectionRatesConfig
    {
        [JsonProperty("parentheticalOrReference")]
        public string ParentheticalOrReference { get; set; } = "1st/ Last";

        [JsonProperty("default")]
        public string Default { get; set; } = "Level 2";
    }

    public sealed class ZoneSettingsConfig
    {
        [JsonProperty("fallbackToSequential")]
        public bool FallbackToSequential { get; set; } = true;

        [JsonProperty("sequentialWarningMessage")]
        public string SequentialWarningMessage { get; set; }
            = "Drawing zones unavailable; using sequential numbering.";
    }

    public sealed class PdfExportConfig
    {
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        [JsonProperty("allSheets")]
        public bool AllSheets { get; set; } = true;
    }

    public sealed class ExtractionConfig
    {
        [JsonProperty("excludeTitleBlockNotes")]
        public bool ExcludeTitleBlockNotes { get; set; } = true;
    }
}
