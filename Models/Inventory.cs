using InventoryManagementV2.Services;

namespace InventoryManagementV2.Models;

// Coordinates product and category collections and is the single place where inventory mutations occur.
public class Inventory
{
    // A dictionary provides efficient product lookup by ID, while a list preserves root-category order.
    private readonly Dictionary<int, Product> _products = new();
    private readonly List<Category> _rootCategories = new();

    // Subscribers such as a storage component can react to successful changes without the model
    // depending directly on persistence or console code.
    public event Action? Changed;

    // Expose collection views for inspection while keeping collection mutation inside Inventory.
    public IReadOnlyCollection<Product> Products => _products.Values;
    public IReadOnlyList<Category> RootCategories => _rootCategories;

    // Validate the category, create a product with a generated ID, reject duplicate names,
    // then publish the completed mutation to listeners.
    public Product AddProduct(string name, string categoryName, decimal price, int quantity,
                              double weightKg = 0, int minStockThreshold = 5)
    {
        this.ValidateCategoryExists(categoryName);

        var id = IdGenerator.NextId();
        var product = new Product(id, name, categoryName, price, quantity,
                                  new Product.ProductSpec(weightKg, minStockThreshold));

        // Compare names without case sensitivity so capitalization cannot bypass uniqueness.
        if (_products.Values.Any(p => p.Name.Equals(product.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Product '{product.Name}' already exists.");

        _products.Add(id, product);
        OnChanged();
        return product;
    }

    // Restore a saved product without triggering Changed; loading is initialization, not a new user mutation.
    public void AddLoadedProduct(Product product)
    {
        if (product is null) throw new ArgumentNullException(nameof(product));
        if (_products.ContainsKey(product.Id))
            throw new ArgumentException($"Duplicate product Id {product.Id}.");

        _products.Add(product.Id, product);
        IdGenerator.EnsureAtLeast(product.Id);
    }

    // Update only an existing product. Product setters validate the new price and quantity,
    // and the optional flag leaves discontinued state untouched when omitted.
    public void UpdateProduct(int id, decimal newPrice, int newQuantity, bool? discontinued = null)
    {
        if (!_products.TryGetValue(id, out var product))
            throw new ArgumentException($"Product Id {id} not found.");

        product.Price = newPrice;
        product.Quantity = newQuantity;
        if (discontinued.HasValue) product.IsDiscontinued = discontinued.Value;
        OnChanged();
    }

    // Adjust stock by a signed amount, rejecting an adjustment that would produce a negative count.
    public void AdjustStock(int id, int delta)
    {
        if (!_products.TryGetValue(id, out var product))
            throw new ArgumentException($"Product Id {id} not found.");

        int updated = product.Quantity + delta;
        if (updated < 0)
            throw new ArgumentException($"Stock adjustment would make quantity negative ({updated}).");

        product.Quantity = updated;
        OnChanged();
    }

    // Remove by ID and notify listeners only when an item was actually removed.
    public void RemoveProduct(int id)
    {
        if (!_products.Remove(id))
            throw new ArgumentException($"Product Id {id} not found.");
        OnChanged();
    }

    // Return the requested product or fail explicitly if its ID is not present.
    public Product FindProduct(int id)
    {
        return _products.TryGetValue(id, out var p)
            ? p
            : throw new ArgumentException($"Product Id {id} not found.");
    }

    // Filter the current products by their computed status without creating another stored collection.
    public IEnumerable<Product> GetProductsByStatus(StockStatus status)
    {
        return _products.Values.Where(p => p.Status == status);
    }

    // Create a category either at the root level or underneath an existing parent.
    // Category handles duplicate child names; roots are checked here because they have no parent.
    public void AddCategory(string name, string description = "", string? parentCategoryName = null)
    {
        var category = new Category(name, description);

        if (string.IsNullOrWhiteSpace(parentCategoryName))
        {
            if (_rootCategories.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"Root category '{name}' already exists.");
            _rootCategories.Add(category);
        }
        else
        {
            var parent = FindCategory(parentCategoryName)
                ?? throw new ArgumentException($"Parent category '{parentCategoryName}' not found.");
            parent.AddSubCategory(category);
        }

        OnChanged();
    }

    // Rebuild a category hierarchy from persisted data without notifying save listeners during loading.
    public void AddLoadedCategory(string name, string description, string? parentCategoryName)
    {
        var category = new Category(name, description);
        if (string.IsNullOrWhiteSpace(parentCategoryName))
        {
            _rootCategories.Add(category);
        }
        else
        {
            var parent = FindCategory(parentCategoryName)
                ?? throw new ArgumentException($"Parent category '{parentCategoryName}' not found while loading.");
            parent.AddSubCategory(category);
        }
    }

    // Search every root and its descendants, returning the first case-insensitive name match.
    public Category? FindCategory(string name)
    {
        foreach (var root in _rootCategories)
        {
            var found = FindCategoryRecursive(root, name);
            if (found is not null) return found;
        }
        return null;
    }

    // Depth-first helper that checks the current node before searching its child branches.
    private Category? FindCategoryRecursive(Category node, string name)
    {
        if (node.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            return node;
        foreach (var child in node.SubCategories)
        {
            var found = FindCategoryRecursive(child, name);
            if (found is not null) return found;
        }
        return null;
    }

    // Products may only reference categories that already exist in this inventory hierarchy.
    private void ValidateCategoryExists(string categoryName)
    {
        if (FindCategory(categoryName) is null)
            throw new ArgumentException($"Category '{categoryName}' does not exist.");
    }

    // Centralize notification so each successful public mutation has the same event behavior.
    private void OnChanged() => Changed?.Invoke();
}
