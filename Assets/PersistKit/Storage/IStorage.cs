namespace PersistKit.Storage
{
    public interface IStorage
    {
        void Write(string path, byte[] data);
        byte[] Read(string path);
        bool Exists(string path);
    }
}