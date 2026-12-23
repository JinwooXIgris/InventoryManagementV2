using System.Text;
using InventoryManagementV2.Models;

namespace InventoryManagementV2.Services;

// Builds report text independently from console I/O, so reports can also be reused or tested elsewhere.
public static class ReportBuilder
{
    // A generic table formatter accepts any row type and lets the caller choose how each row becomes columns.
    public static string FormatTable<T>(IEnumerable<T> items, Func<T, string[]> columns, string[] headers)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(" | ", headers));
        builder.AppendLine(new string('-', headers.Sum(header => header.Length + 3)));

        foreach (var item in items)
        {
            builder.AppendLine(string.Join(" | ", columns(item)));
        }

        return builder.ToString();
    }

    // Summarize counts for every stock state, calculate stock value, and list items needing attention.
    public static string BuildStockReport(Inventory inventory)
    {
        var builder = new StringBuilder();

        builder.AppendLine("=== Stock Status Summary ===");
        foreach (StockStatus status in Enum.GetValues(typeof(StockStatus)))
        {
            int count = inventory.GetProductsByStatus(status).Count();
            builder.AppendLine($"{status,-12}: {count}");
        }

        decimal totalValue = inventory.Products.Sum(product => product.Price * product.Quantity);
        builder.AppendLine($"Total inventory value: {totalValue:0.00}");

        var lowStockItems = inventory.Products
            .Where(product => product.Status is StockStatus.LowStock or StockStatus.OutOfStock)
            .ToList();

        builder.AppendLine();
        builder.AppendLine("=== Alerts (Low/Out of Stock) ===");
        if (lowStockItems.Count == 0)
        {
            builder.AppendLine("None.");
        }
        else
        {
            builder.Append(FormatTable(
                lowStockItems,
                product => new[]
                {
                    product.Id.ToString(),
                    product.Name,
                    product.Quantity.ToString(),
                    product.Status.ToString()
                },
                new[] { "Id", "Name", "Qty", "Status" }));
        }

        return builder.ToString();
    }
}