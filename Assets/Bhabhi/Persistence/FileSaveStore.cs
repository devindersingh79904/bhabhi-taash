using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Profile;

namespace Bhabhi.Persistence
{
    /// <summary>
    /// Stores the save in one file, replaced atomically. The previous version is kept as ".bak" and used
    /// when the main file is damaged. An unreadable file is kept as ".bad" instead of being overwritten.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _path;
        private readonly IScoreLogger _log;

        public FileSaveStore(string path, IScoreLogger log = null)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _log = log;
        }

        private string BackupPath => _path + ".bak";

        public SaveData Load()
        {
            if (TryRead(_path, out SaveData data)) return data;
            if (TryRead(BackupPath, out data))
            {
                _log?.Write(LogLevel.WARN, "save damaged or missing, restored from backup");
                return data;
            }
            if (File.Exists(_path) || File.Exists(BackupPath)) _log?.Write(LogLevel.WARN, "save damaged, default profile restored");
            return new SaveData();
        }

        public bool Save(SaveData data)
        {
            string temp = _path + ".tmp";
            try
            {
                string folder = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(temp, SaveCodec.Encode(data), new UTF8Encoding(false));
                if (File.Exists(_path)) File.Replace(temp, _path, TryRead(_path, out _) ? BackupPath : _path + ".bad");
                else File.Move(temp, _path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _log?.Write(LogLevel.ERROR, "save failed: " + e.GetType().Name);
                return false;
            }
        }

        private bool TryRead(string path, out SaveData data)
        {
            data = null;
            try
            {
                var ignored = new List<string>();
                if (!File.Exists(path) || !SaveCodec.TryDecode(File.ReadAllText(path), out data, ignored)) return false;
                if (ignored.Count > 0) _log?.Write(LogLevel.WARN, "save values not recognised, defaults used: " + string.Join(",", ignored));
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
