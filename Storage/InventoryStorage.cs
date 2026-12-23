using System.Globalization;
using InventoryManagementV2.Models;
using InventoryManagementV2.Services;

namespace InventoryManagementV2.Storage;

// Connects Inventory's in-memory state to text repositories for startup loading and save-on-change persistence.
public class InventoryStorage
{
    private readonly TextRepository<Product> _productRepo;
    private readonly TextRepository<CategoryDto> _categoryRepo;
    private readonly Inventory _inventory;

    // A private DTO records a category's parent name because the model stores hierarchy
    // through child collections, while a flat file needs an explicit parent reference.
    private class CategoryDto
    {
        public string Name { get; }
        public string Description { get; }
        public string? ParentName { get; }

        public CategoryDto(string name, string description, string? parentName)
        {
            Name = name;
            Description = description;
            ParentName = parentName;
        }
    }

    public InventoryStorage(Inventory inventory)
    {
        this._inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

        _productRepo = new TextRepository<Product>(
            StorageConfig.ProductsFile,
            SerializeProduct,
            DeserializeProduct);

        _categoryRepo = new TextRepository<CategoryDto>(
            StorageConfig.CategoriesFile,
            SerializeCategoryDto,
            DeserializeCategoryDto);

        // Subscribe once so each successful inventory mutation persists the current state.
        // Persistence errors are reported without undoing the in-memory change or crashing the app.
        _inventory.Changed += () =>
        {
            try
            {
                Save();
            }
            catch (StorageException ex)
            {
                Console.Error.WriteLine($"[Persistence Warning] {ex.Message}");
            }
        };
    }

    // Recreate categories before products so product references can target existing category names.
    // Category lines are retried in passes because a child may occur before its parent in the file.
    public void Load()
    {
        var categoryDtos = _categoryRepo.LoadAll();
        var remaining = new List<CategoryDto>(categoryDtos);
        int guard = 0;

        while (remaining.Count > 0 && guard < categoryDtos.Count + 2)
        {
            guard++;
            var nextRemaining = new List<CategoryDto>();

            foreach (var dto in remaining)
            {
                try
                {
                    _inventory.AddLoadedCategory(dto.Name, dto.Description, dto.ParentName);
                }
                catch (ArgumentException)
                {
                    // The requested parent may be later in the file, so give it another pass.
                    nextRemaining.Add(dto);
                }
            }

            if (nextRemaining.Count == remaining.Count)
            {
                throw new StorageException(
                    "Could not resolve category hierarchy while loading categories.",
                    StorageConfig.CategoriesFile);
            }

            remaining = nextRemaining;
        }

        var products = _productRepo.LoadAll();
        foreach (var product in products)
        {
            try
            {
                _inventory.AddLoadedProduct(product);
            }
            catch (ArgumentException ex)
            {
                // Duplicate IDs should not prevent other valid products from being restored.
                Console.Error.WriteLine($"[Load Warning] Skipped product: {ex.Message}");
            }
        }

        // Advance the shared sequence past all restored IDs so future products cannot reuse them.
        IdGenerator.EnsureAtLeast(_inventory.Products.Count == 0 ? 0 : _inventory.Products.Max(p => p.Id));
    }

    // Flatten the category tree into parent-linked records and save both files from current inventory state.
    public void Save()
    {
        var categoryDtos = new List<CategoryDto>();
        foreach (var root in _inventory.RootCategories)
        {
            FlattenCategory(root, null, categoryDtos);
        }

        _categoryRepo.SaveAll(categoryDtos);
        _productRepo.SaveAll(_inventory.Products);
    }

    // Walk each category branch depth-first, recording the parent name needed to rebuild the tree.
    private void FlattenCategory(Category node, string? parentName, List<CategoryDto> output)
    {
        output.Add(new CategoryDto(node.Name, node.Description, parentName));
        foreach (var child in node.SubCategories)
        {
            FlattenCategory(child, node.Name, output);
        }
    }

    // Product record fields: Id|Name|Category|Price|Quantity|WeightKg|MinThreshold|IsDiscontinued.
    private static string SerializeProduct(Product product)
    {
        string delimiter = StorageConfig.Delimiter.ToString();
        return string.Join(delimiter,
            product.Id.ToString(CultureInfo.InvariantCulture),
            Escape(product.Name),
            Escape(product.CategoryName),
            product.Price.ToString(CultureInfo.InvariantCulture),
            product.Quantity.ToString(CultureInfo.InvariantCulture),
            product.Spec.WeightKg.ToString(CultureInfo.InvariantCulture),
            product.Spec.MinStockThreshold.ToString(CultureInfo.InvariantCulture),
            product.IsDiscontinued ? "1" : "0");
    }

    // Parse invariant numeric fields so saved data remains readable regardless of machine culture.
    private static Product DeserializeProduct(string line)
    {
        var parts = line.Split(StorageConfig.Delimiter);
        if (parts.Length != 8)
            throw new FormatException($"Expected 8 fields, got {parts.Length}.");

        int id = int.Parse(parts[0], CultureInfo.InvariantCulture);
        string name = Unescape(parts[1]);
        string category = Unescape(parts[2]);
        decimal price = decimal.Parse(parts[3], CultureInfo.InvariantCulture);
        int quantity = int.Parse(parts[4], CultureInfo.InvariantCulture);
        double weight = double.Parse(parts[5], CultureInfo.InvariantCulture);
        int minThreshold = int.Parse(parts[6], CultureInfo.InvariantCulture);
        bool discontinued = parts[7] switch
        {
            "0" => false,
            "1" => true,
            _ => throw new FormatException("Discontinued flag must be 0 or 1.")
        };

        return new Product(
            id, name, category, price, quantity,
            new Product.ProductSpec(weight, minThreshold))
        {
            IsDiscontinued = discontinued
        };
    }

    // Category record fields: Name|Description|ParentName; an empty parent field marks a root.
    private static string SerializeCategoryDto(CategoryDto dto)
    {
        string delimiter = StorageConfig.Delimiter.ToString();
        return string.Join(delimiter,
            Escape(dto.Name),
            Escape(dto.Description),
            dto.ParentName is null ? "" : Escape(dto.ParentName));
    }

    private static CategoryDto DeserializeCategoryDto(string line)
    {
        var parts = line.Split(StorageConfig.Delimiter);
        if (parts.Length != 3)
            throw new FormatException($"Expected 3 fields, got {parts.Length}.");

        string name = Unescape(parts[0]);
        string description = Unescape(parts[1]);
        string? parentName = string.IsNullOrEmpty(parts[2]) ? null : Unescape(parts[2]);
        return new CategoryDto(name, description, parentName);
    }

    // Escape backslashes before delimiters so text values do not split into extra file fields.
    private static string Escape(string value)
    {
        return value
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty)
            .Replace("\\", "\\\\")
            .Replace(StorageConfig.Delimiter.ToString(), "\\|");
    }

    // Reverse the escaping order used above to recover the original field value.
    private static string Unescape(string value)
    {
        return value
            .Replace("\\|", StorageConfig.Delimiter.ToString())
            .Replace("\\\\", "\\");
    }
}
