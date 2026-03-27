using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace PersistKit.Storage
{
    public class FileStorage : IStorage
    {
        public void Write(string path, byte[] data)
        {
            File.WriteAllBytes(path, data);
        }

        public Task WriteAsync(string path, byte[] data, CancellationToken cancellationToken = default)
        {
            return File.WriteAllBytesAsync(path, data, cancellationToken);
        }

        public byte[] Read(string path)
        {
            return File.ReadAllBytes(path);
        }

        public Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            return File.ReadAllBytesAsync(path, cancellationToken);
        }

        public bool Exists(string path)
        {
            return File.Exists(path);
        }

        public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(File.Exists(path));
        }
    }
}
