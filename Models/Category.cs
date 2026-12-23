// Groups category data and hierarchy behavior in the Models namespace.
namespace InventoryManagementV2.Models;

// Represents an inventory category, including its descriptive data and child categories.
public class Category
{
    // Private backing fields hold category data. The lists are readonly references so callers
    // cannot replace the collections, while this class can still add items to them.
    private string _name = string.Empty;
    private string _description = string.Empty;
    private readonly List<Product> _products = new();
    private readonly List<Category> _subCategories = new();

    // A nested reference type packages the values returned for a concise category overview.
    public class CategorySummary
    {
        // Summary properties are read-only after construction to keep the report snapshot stable.
        public string Name { get; }
        public int DirectSubCategoryCount { get;}
        public int TotalSubCategoryCount { get; }
        public string Description { get; }

        // Receive the precomputed summary values and store them for later display or use.
        public CategorySummary(string name, int directCount, int totalCount, string description)
        {
            Name = name;
            DirectSubCategoryCount = directCount;
            TotalSubCategoryCount = totalCount;
            Description = description;
        }

        // Format all summary values in a human-readable string.
        public override string ToString()
        {
            return $"{Name} (direct: {DirectSubCategoryCount}, total: {TotalSubCategoryCount} - {Description})";

        }
    }

    // Validate category names when assigned and trim incidental leading/trailing spaces.
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Category name cannot be empty.");
            _name = value.Trim();
        }
    }

    // Normalize an optional description; null is treated as an empty description.
    public string Description
    {
        get => _description;
        set => _description = value?.Trim() ?? string.Empty;
    }

    // Expose child categories as a read-only list so callers can inspect the hierarchy
    // without directly changing this category's collection.
    public IReadOnlyList<Category> SubCategories => _subCategories;

    // Initialize through the properties so constructor input receives the same validation
    // and normalization as values assigned later.
    public Category(string name, string description = "")
    {
        this.Name = name;
        this.Description = description;
    }

    // Add a child only when it is non-null, is not this category, and does not duplicate
    // an existing child's name (case-insensitively).
    public void AddSubCategory(Category child)
    {
        if (child is null)
            throw new ArgumentNullException(nameof(child));
        if (this == child)
            throw new ArgumentException("category cannot be its own child.");
        if (_subCategories.Any(c => c.Name.Equals(child.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Subcategory '{child.Name}' already exists under '{Name}'.");
        _subCategories.Add(child);    
    }

    // Traverse each branch recursively. Add one for each direct child, then add that child's
    // descendants, producing the count for the entire hierarchy below this category.
    public int CountTotalSubCategories()
    {
        int total = 0;
        foreach (var child in _subCategories)
        {
            total += 1 + child.CountTotalSubCategories();
        }
        return total;
    }

    // Build a snapshot containing this category's direct-child count and recursive descendant count.
    public CategorySummary GetSummary()
    {
        return new CategorySummary(
            this.Name,
            _subCategories.Count,
            this.CountTotalSubCategories(),
            this.Description
        );
    }

    // Use the category's name as its default text representation.
    public override string ToString() => Name;
}