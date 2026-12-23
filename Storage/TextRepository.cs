using System.Text;

namespace InventoryManagementV2.Storage;

// Reusable text-file persistence for any record type. Callers supply serialization behavior,
// keeping this repository independent of product, category, or other domain-specific formats.
public class TextRepository<T>
{
    public string FilePath { get; }
    private readonly Func<T, string> _serialize;
    private readonly Func<string, T> _deserialize;

    // Store the path and conversion delegates once, rejecting invalid setup at construction time.
    public TextRepository(string filePath, Func<T, string> serialize, Func<string, T> deserialize)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be empty.", nameof(filePath));

        this.FilePath = filePath;
        this._serialize = serialize ?? throw new ArgumentNullException(nameof(serialize));
        this._deserialize = deserialize ?? throw new ArgumentNullException(nameof(deserialize));
    }

    // Read and deserialize non-empty lines. A missing file represents an empty repository;
    // malformed records and file access failures are surfaced as StorageException instances.
    public List<T> LoadAll()
    {
        var items = new List<T>();
        if (!File.Exists(FilePath))
            return items;

        try
        {
            // using disposes the reader even if reading or deserialization fails.
            using var reader = new StreamReader(FilePath, Encoding.UTF8);
            string? line;
            int lineNumber = 0;
            while ((line = reader.ReadLine()) is not null)
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                try
                {
                    items.Add(_deserialize(line));
                }
                catch (Exception ex) when (ex is FormatException or ArgumentException)
                {
                    // Include the record's location so callers can identify and correct bad data.
                    throw new StorageException(
                        $"Invalid record at {FilePath} line {lineNumber}: {ex.Message}",
                        FilePath, ex);
                }
            }
        }
        catch (IOException ex)
        {
            throw new StorageException($"I/O error reading '{FilePath}': {ex.Message}", FilePath, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new StorageException($"Access denied reading '{FilePath}': {ex.Message}", FilePath, ex);
        }

        return items;
    }

    // Serialize records to a sibling temporary file, then replace the destination only after
    // the write succeeds. This reduces the risk of leaving a partially written data file.
    public void SaveAll(IEnumerable<T> items)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));

        string tempPath = FilePath + ".tmp";

        try
        {
            string? directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // The using scope ensures the writer flushes and closes before the temp file is moved.
            using (var writer = new StreamWriter(tempPath, append: false, Encoding.UTF8))
            {
                foreach (var item in items)
                {
                    writer.WriteLine(_serialize(item));
                }
            }

            // Replace the destination only after the complete serialized output has been written.
            File.Move(tempPath, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Failed to save '{FilePath}': {ex.Message}", FilePath, ex);
        }
        finally
        {
            // Remove an unconsumed temporary file, but don't mask the original failure if cleanup fails.
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch
            {
                // Cleanup is best-effort; the original save exception is more useful to the caller.
            }
        }
    }
}
