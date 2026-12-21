// Puts the Product class in the Models namespace, separating model types from services,
// storage code, and the application entry point.
namespace InventoryManagementV2.Models;

// Represents one inventory item and its data, validation rules, and stock status.
public class Product
{
    // Private backing fields store the values exposed through public properties below.
    // Keeping fields private protects the object's data from being changed without validation.
    private int _id;
    private string _name = string.Empty;
    private string _categoryName = string.Empty;
    private decimal _price;
    private int _quantity;
    private bool _isDiscontinued;

    // A nested struct groups fixed physical/specification values that describe a product.
    // Structs are value types, so a copy of ProductSpec contains its own WeightKg and
    // MinStockThreshold values instead of sharing a reference like a class would.
    public struct ProductSpec
    {
        // read-only properties can be read by other code but cannot be assigned after construction
        public double WeightKg { get; }
        public int MinStockThreshold { get; }

        // The constructor creates a valid ProductSpec and validates both measurements first.
        public ProductSpec(double weightKg, int minStockThreshold)
        {
            // Reject negative physical weight rather than allowing an invalid product specification.
            if (weightKg < 0)
                throw new ArgumentException("Weight cannot be negative.", nameof(weightKg));

            // The minimum stock threshold must not be negative because it represents a stock count.
            if (minStockThreshold < 0)
                throw new ArgumentException("Minimum stock threshold cannot be negative.", nameof(minStockThreshold));

            // Store validated constructor values in the read-only properties.
            WeightKg = weightKg;
            MinStockThreshold = minStockThreshold;
        }
    }

    // Properties expose private fields while running validation in their setters when needed.
    public int Id
    {
        get => _id;
        // The setter is private so a caller cannot change the ID after the constructor creates the product.
        private set
        {
            if (value <= 0) throw new ArgumentException("Id must be positive.");
            _id = value;
        }
    }

    public string Name
    {
        get => _name;
        set
        {
            // Whitespace-only names are invalid; Trim removes accidental spaces at both ends.
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Product name cannot be empty.");
            _name = value.Trim();
        }
    }

    public string CategoryName
    {
        get => _categoryName;
        set
        {
            // Validate and normalize category names in the same way as product names.
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Category name cannot be empty.");
            _categoryName = value.Trim();
        }
    }

    public decimal Price
    {
        get => _price;
        set
        {
            // decimal is suitable for currency because it avoids binary floating-point rounding issues.
            if (value < 0)
                throw new ArgumentException("Price cannot be negative.");
            _price = value;
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            // Inventory counts cannot be negative.
            if (value < 0)
                throw new ArgumentException("Quantity cannot be negative.");
            _quantity = value;
        }
    }

    // This state can be read or changed and is stored directly in its backing field.
    public bool IsDiscontinued
    {
        get => _isDiscontinued;
        set => _isDiscontinued = value;
    }

    // Each product has a specification containing weight and low-stock threshold information.
    public ProductSpec Spec { get; set; }

    // Status is a computed property: it has no backing field and is recalculated whenever read.
    // The checks are ordered from highest to lowest priority.
    public StockStatus Status
    {
        get
        {
            if (IsDiscontinued)
                return StockStatus.Discontinued;
            if (Quantity == 0)
                return StockStatus.OutOfStock;
            if (Quantity < Spec.MinStockThreshold)
                return StockStatus.LowStock;
            return StockStatus.InStock;
        }
    }

    // The constructor initializes a complete Product and sends values through the validated properties.
    public Product(int id, string name, string categoryName, decimal price, int quantity, ProductSpec spec)
    {
        // "this" distinguishes the object's properties from constructor parameters with matching names.
        this.Id = id;
        this.Name = name;
        this.CategoryName = categoryName;
        this.Price = price;
        this.Quantity = quantity;
        this.Spec = spec;
    }

    // ToString provides a readable text representation for display, logging, or debugging.
    // It reads the computed Status property rather than storing a separate status value.
    public override string ToString()
    {
        return $"[{Id}] {Name} | Category: {CategoryName} | Price: {Price:0.00} | Quantity: {Quantity} | Status: {Status}";
    }
}