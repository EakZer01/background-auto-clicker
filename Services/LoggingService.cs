using System;
using System.IO;
using System.Text;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Simple thread-safe file logger. Writes one file per day to
    /// %AppData%\BackgroundAutoClicker\Logs\yyyy-MM-dd.log.
    /// Logging must never crash the application, so all IO errors are swallowed
    /// after a best-effort fallback.
    /// </summary>
    public class LoggingService
    {
        private static readonly LoggingService SharedInstance = new LoggingService();

        private readonly object _syncRoot = new object();
        private readonly string _logDirectory;

        public LoggingService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _logDirectory = Path.Combine(appData, "BackgroundAutoClicker", "Logs");
        }

        public static LoggingService Instance
        {
            get { return SharedInstance; }
        }

        public void Info(string message)
        {
            WriteEntry("INFO", message, null);
        }

        public void Warning(string message)
        {
            WriteEntry("WARN", message, null);
        }

        public void Error(string message)
        {
            WriteEntry("ERROR", message, null);
        }

        public void Error(string message, Exception exception)
        {
            WriteEntry("ERROR", message, exception);
        }

        private void WriteEntry(string level, string message, Exception exception)
        {
            try
            {
                StringBuilder line = new StringBuilder();
                line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                line.Append(" [").Append(level).Append("] ");
                line.Append(message ?? string.Empty);
                if (exception != null)
                {
                    line.AppendLine();
                    line.Append("    ").Append(exception.GetType().Name).Append(": ").Append(exception.Message);
                    line.AppendLine();
                    line.Append(exception.StackTrace);
                }

                lock (_syncRoot)
                {
                    if (!Directory.Exists(_logDirectory))
                    {
                        Directory.CreateDirectory(_logDirectory);
                    }
                    string fileName = DateTime.Now.ToString("yyyy-MM-dd") + ".log";
                    File.AppendAllText(Path.Combine(_logDirectory, fileName), line.ToString() + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (IOException)
            {
                // Disk full / file locked: logging is best-effort and must not crash the app.
            }
            catch (UnauthorizedAccessException)
            {
                // No write permission: same as above.
            }
        }
    }
}
