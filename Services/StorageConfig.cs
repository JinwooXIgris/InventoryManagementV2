namespace InventoryManagementV2.Services;

// Centralizes the delimiter and data paths so storage code writes to one predictable location.
public static class StorageConfig
{
    public const char Delimiter = '|';

    // Resolve paths from the application's working directory, keeping runtime data outside source folders.
    public static string DataDirectory => Path.Combine(Directory.GetCurrentDirectory(), "data");
    public static string ProductsFile => Path.Combine(DataDirectory, "products.txt");
    public static string CategoriesFile => Path.Combine(DataDirectory, "categories.txt");
}
