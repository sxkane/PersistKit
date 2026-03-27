using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace PersistKit.Storage
{
    public sealed class MemoryStorage : IStorage
    {
        private static readonly ConcurrentDictionary<string, byte[]> MemoryStore = new();

        public static bool Remove(string path)
        {
            return !string.IsNullOrWhiteSpace(path) && MemoryStore.TryRemove(path, out _);
        }

        public static void ClearAll()
        {
            MemoryStore.Clear();
        }

        public static int Count => MemoryStore.Count;

        public void Write(string path, byte[] data)
        {
            MemoryStore[path] = Clone(data);
        }

        public Task WriteAsync(string path, byte[] data, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            MemoryStore[path] = Clone(data);
            return Task.CompletedTask;
        }

        public byte[] Read(string path)
        {
            return MemoryStore.TryGetValue(path, out var data) ? Clone(data) : null;
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Read(path));
        }

        public bool Exists(string path)
        {
            return MemoryStore.ContainsKey(path);
        }

        public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Exists(path));
        }

        private static byte[] Clone(byte[] data)
        {
            if (data == null)
                return null;

            var copy = new byte[data.Length];
            data.CopyTo(copy, 0);
            return copy;
        }
    }
}
