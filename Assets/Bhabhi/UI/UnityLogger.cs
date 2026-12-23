using System.IO;
using Bhabhi.Core.Config;
using Bhabhi.Core.Logging;
using UnityEngine;

namespace Bhabhi.UI
{
    /// <summary>Sends the docs/logging.md line format to the Unity log (logcat on Android).</summary>
    internal sealed class UnityLogger : IScoreLogger
    {
        private readonly string _correlationId;

        private readonly Core.Logging.LogLevel _minimum;

        public UnityLogger(AppConfig config, string correlationId = null)
        {
            _correlationId = config.LogCorrelationId ? correlationId : null;
            _minimum = config.LogLevel;
        }

        public void Write(Core.Logging.LogLevel level, string message, string filePath = "", int lineNumber = 0)
        {
            if (level < _minimum) return;
            using var writer = new StringWriter();
            new SimpleConsoleLogger(writer, _correlationId).Write(level, message, filePath, lineNumber);
            LogType type = level >= Core.Logging.LogLevel.ERROR ? LogType.Error
                : level == Core.Logging.LogLevel.WARN ? LogType.Warning
                : LogType.Log;
            Debug.unityLogger.Log(type, writer.ToString().TrimEnd());
        }
    }
}
