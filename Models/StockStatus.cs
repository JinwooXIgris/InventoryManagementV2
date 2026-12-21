// The namespace organizes related classes and enums in one project area.
namespace InventoryManagementV2.Models;

// An enum defines a named set of possible stock states.
// This gives StockStatus better readability and type safety than using strings or numbers.
public enum StockStatus
{
    OutOfStock, // Quantity is zero.
    LowStock, // Quantity is positive but below the product's minimum threshold.
    InStock, // Quantity meets or exceeds the product's minimum threshold.
    Discontinued // The product is no longer being sold or restocked.
}