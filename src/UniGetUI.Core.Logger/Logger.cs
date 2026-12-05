using Diagnostics = System.Diagnostics;

namespace UniGetUI.Core.Logging
{
    public static class Logger
    {
        private static readonly List<LogEntry> LogContents = [];

        // String parameter log functions
        public static void ImportantInfo(string s, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + s);
            AddEntry(s, LogEntry.SeverityLevel.Success);
        }

        public static void Debug(string s, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + s);
            AddEntry(s, LogEntry.SeverityLevel.Debug);
        }

        public static void Info(string s, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + s);
            AddEntry(s, LogEntry.SeverityLevel.Info);
        }

        public static void Warn(string s, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + s);
            AddEntry(s, LogEntry.SeverityLevel.Warning);
        }

        public static void Error(string s, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + s);
            AddEntry(s, LogEntry.SeverityLevel.Error);
        }

        // Exception parameter log functions
        public static void ImportantInfo(Exception e, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + e.ToString());
            AddEntry(e.ToString(), LogEntry.SeverityLevel.Success);
        }

        public static void Debug(Exception e, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + e.ToString());
            AddEntry(e.ToString(), LogEntry.SeverityLevel.Debug);
        }

        public static void Info(Exception e, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + e.ToString());
            AddEntry(e.ToString(), LogEntry.SeverityLevel.Info);
        }

        public static void Warn(Exception e, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + e.ToString());
            AddEntry(e.ToString(), LogEntry.SeverityLevel.Warning);
        }

        public static void Error(Exception e, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            Diagnostics.Debug.WriteLine($"[{caller}] " + e.ToString());
            AddEntry(e.ToString(), LogEntry.SeverityLevel.Error);
        }

        private static void AddEntry(string content, LogEntry.SeverityLevel severity)
        {
            lock (LogContents)
                LogContents.Add(new LogEntry(content, severity));
        }

        public static LogEntry[] GetLogs()
        {
            lock (LogContents)
                return LogContents.ToArray();
        }
    }
}
