using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PersistKit.Storage
{
    public sealed class PlayerPrefsStorage : IStorage
    {
        public static bool Remove(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !PlayerPrefs.HasKey(path))
                return false;

            PlayerPrefs.DeleteKey(path);
            PlayerPrefs.Save();
            return true;
        }

        public void Write(string path, byte[] data)
        {
            PlayerPrefs.SetString(path, Encode(data));
            PlayerPrefs.Save();
        }

        public Task WriteAsync(string path, byte[] data, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Write(path, data);
            return Task.CompletedTask;
        }

        public byte[] Read(string path)
        {
            if (!PlayerPrefs.HasKey(path))
                return null;

            var stored = PlayerPrefs.GetString(path, string.Empty);
            return Decode(stored);
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Read(path));
        }

        public bool Exists(string path)
        {
            return PlayerPrefs.HasKey(path);
        }

        public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Exists(path));
        }

        private static string Encode(byte[] data)
        {
            if (data == null || data.Length == 0)
                return string.Empty;

            return Convert.ToBase64String(data);
        }

        private static byte[] Decode(string encoded)
        {
            if (string.IsNullOrEmpty(encoded))
                return Array.Empty<byte>();

            return Convert.FromBase64String(encoded);
        }
    }
}
