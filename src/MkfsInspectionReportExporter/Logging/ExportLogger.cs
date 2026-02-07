using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MkfsInspectionReportExporter.Logging
{
    /// <summary>
    /// Simple file + in-memory logger for a single export session.
    /// </summary>
    public sealed class ExportLogger : IDisposable
    {
        private readonly StringBuilder _buffer = new StringBuilder();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private StreamWriter _fileWriter;

        public IReadOnlyList<string> Warnings => _warnings;
        public IReadOnlyList<string> Errors => _errors;

        /// <summary>
        /// Initialise the logger. If <paramref name="logFilePath"/> is provided a log
        /// file is opened for writing.
        /// </summary>
        public ExportLogger(string logFilePath = null)
        {
            if (!string.IsNullOrEmpty(logFilePath))
            {
                try
                {
                    string dir = Path.GetDirectoryName(logFilePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    _fileWriter = new StreamWriter(logFilePath, append: false, encoding: Encoding.UTF8);
                    _fileWriter.AutoFlush = true;
                }
                catch
                {
                    _fileWriter = null;
                }
            }
        }

        public void Info(string message)
        {
            string line = $"[INFO  {DateTime.Now:HH:mm:ss}] {message}";
            _buffer.AppendLine(line);
            _fileWriter?.WriteLine(line);
        }

        public void Warn(string message)
        {
            string line = $"[WARN  {DateTime.Now:HH:mm:ss}] {message}";
            _buffer.AppendLine(line);
            _warnings.Add(message);
            _fileWriter?.WriteLine(line);
        }

        public void Error(string message, Exception ex = null)
        {
            string line = ex != null
                ? $"[ERROR {DateTime.Now:HH:mm:ss}] {message} — {ex.GetType().Name}: {ex.Message}"
                : $"[ERROR {DateTime.Now:HH:mm:ss}] {message}";
            _buffer.AppendLine(line);
            _errors.Add(message);
            _fileWriter?.WriteLine(line);
            if (ex != null)
                _fileWriter?.WriteLine($"   {ex.StackTrace}");
        }

        /// <summary>Return the complete in-memory log.</summary>
        public string GetFullLog() => _buffer.ToString();

        public void Dispose()
        {
            _fileWriter?.Flush();
            _fileWriter?.Dispose();
            _fileWriter = null;
        }
    }
}
