using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MkfsInspectionReportExporter.Models;

namespace MkfsInspectionReportExporter.UI
{
    /// <summary>
    /// Export dialog for the Inspection Report Exporter.
    /// Collects output folder, job number, part number, revision, date, and options.
    /// </summary>
    public sealed class ExportDialog : Form
    {
        // Controls
        private TextBox _txtOutputFolder;
        private Button _btnBrowse;
        private TextBox _txtJobNumber;
        private TextBox _txtPartNumber;
        private TextBox _txtRevision;
        private DateTimePicker _dtpDate;
        private TextBox _txtTemplatePath;
        private Button _btnBrowseTemplate;
        private CheckBox _chkExportPdf;
        private CheckBox _chkIncludeTitleBlockNotes;
        private Button _btnExport;
        private Button _btnCancel;

        /// <summary>
        /// The export settings populated by this dialog. Null if cancelled.
        /// </summary>
        public ExportSettings Result { get; private set; }

        /// <summary>
        /// Create the export dialog with optional pre-filled values.
        /// </summary>
        /// <param name="partNumber">Auto-detected part number (may be null).</param>
        /// <param name="revision">Auto-detected revision (may be null).</param>
        /// <param name="defaultTemplatePath">Default template file path.</param>
        public ExportDialog(string partNumber, string revision, string defaultTemplatePath)
        {
            InitializeComponents();

            _txtPartNumber.Text = partNumber ?? "";
            _txtRevision.Text = revision ?? "";
            _txtTemplatePath.Text = defaultTemplatePath ?? "";
            _dtpDate.Value = DateTime.Today;
        }

        private void InitializeComponents()
        {
            Text = "MKFS - Export Inspection Report";
            Size = new Size(560, 420);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            int y = 15;
            int labelX = 15;
            int inputX = 160;
            int inputW = 260;
            int btnW = 80;

            // Output Folder
            AddLabel("Output Folder:", labelX, y);
            _txtOutputFolder = AddTextBox(inputX, y, inputW - btnW - 5);
            _btnBrowse = AddButton("Browse...", inputX + inputW - btnW, y - 2, btnW);
            _btnBrowse.Click += (s, e) => BrowseFolder();
            y += 32;

            // Job Number
            AddLabel("Job Number: *", labelX, y);
            _txtJobNumber = AddTextBox(inputX, y, inputW);
            y += 32;

            // Part Number
            AddLabel("Part Number:", labelX, y);
            _txtPartNumber = AddTextBox(inputX, y, inputW);
            y += 32;

            // Revision
            AddLabel("Revision:", labelX, y);
            _txtRevision = AddTextBox(inputX, y, inputW);
            y += 32;

            // Date
            AddLabel("Date:", labelX, y);
            _dtpDate = new DateTimePicker
            {
                Location = new Point(inputX, y),
                Width = inputW,
                Format = DateTimePickerFormat.Short,
            };
            Controls.Add(_dtpDate);
            y += 32;

            // Template Path
            AddLabel("Excel Template:", labelX, y);
            _txtTemplatePath = AddTextBox(inputX, y, inputW - btnW - 5);
            _btnBrowseTemplate = AddButton("Browse...", inputX + inputW - btnW, y - 2, btnW);
            _btnBrowseTemplate.Click += (s, e) => BrowseTemplate();
            y += 32;

            // Separator
            y += 5;
            var sep = new Label
            {
                BorderStyle = BorderStyle.Fixed3D,
                Location = new Point(labelX, y),
                Size = new Size(inputX + inputW - labelX, 2),
            };
            Controls.Add(sep);
            y += 12;

            // Options
            AddLabel("Options:", labelX, y);
            y += 20;

            _chkExportPdf = new CheckBox
            {
                Text = "Export PDF of drawing",
                Location = new Point(inputX, y),
                AutoSize = true,
                Checked = true,
            };
            Controls.Add(_chkExportPdf);
            y += 24;

            _chkIncludeTitleBlockNotes = new CheckBox
            {
                Text = "Include title block / sheet format notes",
                Location = new Point(inputX, y),
                AutoSize = true,
                Checked = false,
            };
            Controls.Add(_chkIncludeTitleBlockNotes);
            y += 40;

            // Buttons
            _btnExport = AddButton("Export", inputX + inputW - 170, y, 80);
            _btnExport.Click += (s, e) => OnExport();
            AcceptButton = _btnExport;

            _btnCancel = AddButton("Cancel", inputX + inputW - 80, y, 80);
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            CancelButton = _btnCancel;
        }

        private void OnExport()
        {
            // Validation
            if (string.IsNullOrWhiteSpace(_txtOutputFolder.Text))
            {
                ShowError("Please select an output folder.");
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtJobNumber.Text))
            {
                ShowError("Job Number is required.");
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtTemplatePath.Text) || !File.Exists(_txtTemplatePath.Text))
            {
                ShowError("Please select a valid Excel template file.");
                return;
            }

            Result = new ExportSettings
            {
                OutputFolder = _txtOutputFolder.Text.Trim(),
                JobNumber = _txtJobNumber.Text.Trim(),
                PartNumber = string.IsNullOrWhiteSpace(_txtPartNumber.Text) ? null : _txtPartNumber.Text.Trim(),
                Revision = string.IsNullOrWhiteSpace(_txtRevision.Text) ? null : _txtRevision.Text.Trim(),
                Date = _dtpDate.Value.Date,
                ExportPdf = _chkExportPdf.Checked,
                IncludeTitleBlockNotes = _chkIncludeTitleBlockNotes.Checked,
                TemplatePath = _txtTemplatePath.Text.Trim(),
            };

            DialogResult = DialogResult.OK;
            Close();
        }

        private void BrowseFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select output folder for inspection report";
                if (!string.IsNullOrEmpty(_txtOutputFolder.Text) && Directory.Exists(_txtOutputFolder.Text))
                    dlg.SelectedPath = _txtOutputFolder.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                    _txtOutputFolder.Text = dlg.SelectedPath;
            }
        }

        private void BrowseTemplate()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select Excel Inspection Template";
                dlg.Filter = "Excel Files (*.xlsx)|*.xlsx|All Files (*.*)|*.*";
                if (!string.IsNullOrEmpty(_txtTemplatePath.Text))
                    dlg.FileName = _txtTemplatePath.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                    _txtTemplatePath.Text = dlg.FileName;
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, "Validation Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Helper methods
        private Label AddLabel(string text, int x, int y)
        {
            var label = new Label
            {
                Text = text,
                Location = new Point(x, y + 3),
                AutoSize = true,
            };
            Controls.Add(label);
            return label;
        }

        private TextBox AddTextBox(int x, int y, int width)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Width = width,
            };
            Controls.Add(tb);
            return tb;
        }

        private Button AddButton(string text, int x, int y, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Width = width,
            };
            Controls.Add(btn);
            return btn;
        }
    }
}
