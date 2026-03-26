using System.IO;

namespace PersistKit.Storage
{
    public class FileStorage : IStorage
    {
        public void Write(string path, byte[] data)
        {
            File.WriteAllBytes(path, data);
        }

        public byte[] Read(string path)
        {
            return File.ReadAllBytes(path);
        }

        public bool Exists(string path)
        {
            return File.Exists(path);
        }
    }
}