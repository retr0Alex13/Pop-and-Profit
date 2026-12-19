using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace PopAndProfit
{
    internal sealed class SaveSlot
    {
        [Serializable]
        private sealed class Envelope
        {
            public string payload;
            public string checksum;
        }

        private readonly string directory;
        private string Primary => Path.Combine(directory, "save.json");
        private string Backup => Path.Combine(directory, "save.backup.json");
        internal bool HasData => File.Exists(Primary) || File.Exists(Backup);

        internal SaveSlot(string directory) => this.directory = directory;

        internal SessionSnapshot Read(Func<SessionSnapshot, bool> validate, out bool fromBackup)
        {
            SessionSnapshot state = ReadFile(Primary, validate);
            fromBackup = false;
            if (state != null) return state;
            state = ReadFile(Backup, validate);
            fromBackup = state != null;
            return state;
        }

        private static SessionSnapshot ReadFile(string path, Func<SessionSnapshot, bool> validate)
        {
            if (!File.Exists(path)) return null;
            try
            {
                Envelope envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                if (envelope == null || string.IsNullOrEmpty(envelope.payload) || envelope.checksum != Checksum(envelope.payload)) return null;
                SessionSnapshot state = JsonUtility.FromJson<SessionSnapshot>(envelope.payload);
                return validate(state) ? state : null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning("Campaign save could not be read: " + error.Message);
                return null;
            }
        }

        internal void Write(SessionSnapshot state, Func<SessionSnapshot, bool> validate)
        {
            Directory.CreateDirectory(directory);
            string payload = JsonUtility.ToJson(state);
            var envelope = new Envelope { payload = payload, checksum = Checksum(payload) };
            string temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope));
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (!File.Exists(Primary)) File.Move(temporary, Primary);
                else if (ReadFile(Primary, validate) != null) File.Replace(temporary, Primary, Backup);
                else File.Replace(temporary, Primary, null);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static string Checksum(string payload)
        {
            using SHA256 sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }
    }
}
