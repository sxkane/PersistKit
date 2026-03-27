using System.Threading;
using System.Threading.Tasks;

namespace PersistKit.Storage
{
    /// <summary>
    /// Raw byte persistence abstraction used beneath formatters and document management.
    /// A storage backend only needs to store and retrieve byte blobs by path/key.
    /// </summary>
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
