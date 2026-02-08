using System;
using System.IO;
using Xunit;
using MkfsInspectionReportExporter.Logging;

namespace MkfsInspectionReportExporter.Tests
{
    public class ExportLoggerTests
    {
        [Fact]
        public void Info_AddsToBuffer()
        {
            using (var logger = new ExportLogger())
            {
                logger.Info("test message");

                string log = logger.GetFullLog();
                Assert.Contains("test message", log);
                Assert.Contains("[INFO", log);
            }
        }

        [Fact]
        public void Warn_AddsToWarningsList()
        {
            using (var logger = new ExportLogger())
            {
                logger.Warn("warning message");

                Assert.Single(logger.Warnings);
                Assert.Equal("warning message", logger.Warnings[0]);
            }
        }

        [Fact]
        public void Warn_AppearsInBuffer()
        {
            using (var logger = new ExportLogger())
            {
                logger.Warn("warning message");

                string log = logger.GetFullLog();
                Assert.Contains("warning message", log);
                Assert.Contains("[WARN", log);
            }
        }

        [Fact]
        public void Error_AddsToErrorsList()
        {
            using (var logger = new ExportLogger())
            {
                logger.Error("error message");

                Assert.Single(logger.Errors);
                Assert.Equal("error message", logger.Errors[0]);
            }
        }

        [Fact]
        public void Error_WithException_ContainsExceptionType()
        {
            using (var logger = new ExportLogger())
            {
                var ex = new InvalidOperationException("test exception");
                logger.Error("something broke", ex);

                string log = logger.GetFullLog();
                Assert.Contains("InvalidOperationException", log);
                Assert.Contains("test exception", log);
                Assert.Contains("[ERROR", log);
            }
        }

        [Fact]
        public void MultipleMessages_AllInBuffer()
        {
            using (var logger = new ExportLogger())
            {
                logger.Info("info1");
                logger.Warn("warn1");
                logger.Error("err1");
                logger.Info("info2");

                string log = logger.GetFullLog();
                Assert.Contains("info1", log);
                Assert.Contains("warn1", log);
                Assert.Contains("err1", log);
                Assert.Contains("info2", log);
            }
        }

        [Fact]
        public void Warnings_And_Errors_CountsCorrect()
        {
            using (var logger = new ExportLogger())
            {
                logger.Info("info");
                logger.Warn("w1");
                logger.Warn("w2");
                logger.Error("e1");

                Assert.Equal(2, logger.Warnings.Count);
                Assert.Equal(1, logger.Errors.Count);
            }
        }

        [Fact]
        public void NoFilePath_DoesNotThrow()
        {
            using (var logger = new ExportLogger(null))
            {
                logger.Info("in-memory only");
                logger.Warn("warning");
                logger.Error("error");

                Assert.Contains("in-memory only", logger.GetFullLog());
            }
        }

        [Fact]
        public void WithFilePath_WritesToFile()
        {
            string tempFile = Path.Combine(Path.GetTempPath(),
                $"ire_test_{Guid.NewGuid():N}.log");

            try
            {
                using (var logger = new ExportLogger(tempFile))
                {
                    logger.Info("file test");
                    logger.Warn("file warn");
                }

                Assert.True(File.Exists(tempFile));
                string contents = File.ReadAllText(tempFile);
                Assert.Contains("file test", contents);
                Assert.Contains("file warn", contents);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        [Fact]
        public void Dispose_IsIdempotent()
        {
            var logger = new ExportLogger();
            logger.Info("test");
            logger.Dispose();
            logger.Dispose(); // should not throw
        }
    }
}
