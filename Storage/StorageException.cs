namespace InventoryManagementV2.Storage;

// Represents a storage-related failure while retaining the file path and original cause
// so callers can report useful context or inspect the underlying exception.
public class StorageException : Exception
{
    public string? FilePath { get; }

    public StorageException(string message, string? filePath = null, Exception? inner = null)
        : base(message, inner)
    {
        FilePath = filePath;
    }
}
