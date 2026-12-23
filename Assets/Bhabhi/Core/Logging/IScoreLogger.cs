using System.Runtime.CompilerServices;

namespace Bhabhi.Core.Logging
{
    /// <summary>
    /// Log level tokens, literal uppercase per docs/logging.md §Levels. Values are ordered so a
    /// minimum-severity filter works with plain numeric comparison.
    /// </summary>
    public enum LogLevel
    {
        DEBUG = 0,
        INFO = 1,
        WARN = 2,
        ERROR = 3,
        FATAL = 4,
    }

    /// <summary>
    /// Structured logger seam injected into engine types (architecture.md §2: one sink instance is
    /// bound to the match lifetime and carries correlation-id/user-id context). Caller file/line is
    /// captured via [CallerFilePath]/[CallerLineNumber] so consumers report their OWN site in the
    /// fixed grammar `[yyyy-MM-dd] [HH:mm:ss.SSS IST] [LEVEL] [corr-id] [user-id] [File.cs:line] message`.
    /// Missing values must render as literal `[-]` (logging.md field spec) — that normalization is the
    /// implementation's job (<see cref="SimpleConsoleLogger"/>), not each caller's.
    /// </summary>
    public interface IScoreLogger
    {
        void Write(LogLevel level, string message, [CallerFilePath] string filePath = "", [CallerLineNumber] int lineNumber = 0);
    }
}