using System.Threading;
using System.Threading.Tasks;

namespace PersistKit.Storage
{
    public interface IStorage
    {
        void Write(string path, byte[] data);
        Task WriteAsync(string path, byte[] data, CancellationToken cancellationToken = default);
        byte[] Read(string path);
        Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default);
        bool Exists(string path);
        Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);
    }
}
