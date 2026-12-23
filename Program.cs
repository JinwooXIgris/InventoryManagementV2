using System.Globalization;
using InventoryManagementV2.Models;
using InventoryManagementV2.Services;
using InventoryManagementV2.Storage;

var inventory = new Inventory();
var storage = new InventoryStorage(inventory);

// Load persisted state before accepting commands. A storage failure is reported, but the
// application can still start with an empty in-memory inventory.
try
{
	storage.Load();
	Console.WriteLine("Loaded existing inventory data.");
}
catch (StorageException ex)
{
	Console.WriteLine($"Startup warning: could not load data ({ex.Message}). Starting fresh.");
}

// Keep the menu running after individual input or domain errors so the user can try again.
bool running = true;
while (running)
{
	PrintMenu();
	Console.Write("Select option: ");
	string? choice = Console.ReadLine()?.Trim();

	// End cleanly if standard input is closed, rather than repeatedly displaying a menu at EOF.
	if (choice is null)
		break;
	if (choice == "0")
	{
		running = false;
		continue;
	}

	try
	{
		switch (choice)
		{
			case "1":
				AddProductFlow(inventory);
				break;
			case "2":
				ListProducts(inventory);
				break;
			case "3":
				AdjustStockFlow(inventory);
				break;
			case "4":
				AddCategoryFlow(inventory);
				break;
			case "5":
				ShowCategories(inventory);
				break;
			case "6":
				RemoveProductFlow(inventory);
				break;
			case "7":
				ShowStockReport(inventory);
				break;
			case "8":
				ShowCategorySummaries(inventory);
				break;
			default:
				Console.WriteLine("Unknown option.");
				break;
		}
	}
	catch (StorageException ex)
	{
		Console.WriteLine($"Storage error: {ex.Message}");
	}
	catch (FormatException ex)
	{
		Console.WriteLine($"Input format error: {ex.Message}");
	}
	catch (ArgumentException ex)
	{
		Console.WriteLine($"Invalid operation: {ex.Message}");
	}
	catch (Exception ex)
	{
		Console.WriteLine($"Unexpected error: {ex.Message}");
	}
	finally
	{
		// Restore terminal styling after each operation, including error paths.
		Console.ResetColor();
		Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Operation finished.");
	}
}

Console.WriteLine("Goodbye.");

// Keep menu rendering separate from command handling so the main loop stays easy to scan.
static void PrintMenu()
{
	Console.WriteLine("\n=== Inventory Management v2 ===");
	Console.WriteLine("1. Add product");
	Console.WriteLine("2. List products");
	Console.WriteLine("3. Adjust stock");
	Console.WriteLine("4. Add category");
	Console.WriteLine("5. Show categories");
	Console.WriteLine("6. Remove product");
	Console.WriteLine("7. Stock report");
	Console.WriteLine("8. Category summaries");
	Console.WriteLine("0. Exit");
}

// Collect product input and use invariant culture for decimal measurements/prices so
// values such as 14.99 are accepted consistently regardless of operating-system locale.
static void AddProductFlow(Inventory inventory)
{
	Console.Write("Category name: "); string category = ReadRequired("Category");
	Console.Write("Product name: "); string name = ReadRequired("Name");
	Console.Write("Price: "); decimal price = decimal.Parse(Console.ReadLine() ?? "", CultureInfo.InvariantCulture);
	Console.Write("Quantity: "); int quantity = int.Parse(Console.ReadLine() ?? "", CultureInfo.InvariantCulture);
	Console.Write("Weight kg (optional, Enter=0): ");
	string? weightInput = Console.ReadLine();
	double weight = string.IsNullOrWhiteSpace(weightInput)
		? 0
		: double.Parse(weightInput, CultureInfo.InvariantCulture);
	Console.Write("Min stock threshold (Enter=5): ");
	string? thresholdInput = Console.ReadLine();
	int threshold = string.IsNullOrWhiteSpace(thresholdInput)
		? 5
		: int.Parse(thresholdInput, CultureInfo.InvariantCulture);

	var product = inventory.AddProduct(name, category, price, quantity, weight, threshold);
	Console.WriteLine($"Added: {product}");
}

// Show all products, with an explicit empty-state message for a new inventory.
static void ListProducts(Inventory inventory)
{
	if (inventory.Products.Count == 0)
	{
		Console.WriteLine("No products.");
		return;
	}

	foreach (var product in inventory.Products)
		Console.WriteLine(product);
}

// Parse an ID and signed stock delta, then delegate quantity validation and persistence
// notification to Inventory.AdjustStock.
static void AdjustStockFlow(Inventory inventory)
{
	Console.Write("Product Id: "); int id = int.Parse(Console.ReadLine() ?? "", CultureInfo.InvariantCulture);
	Console.Write("Delta (+/-): "); int delta = int.Parse(Console.ReadLine() ?? "", CultureInfo.InvariantCulture);
	inventory.AdjustStock(id, delta);
	Console.WriteLine("Stock adjusted.");
}

// Create a root category when no parent is entered, or add it under the named parent.
static void AddCategoryFlow(Inventory inventory)
{
	Console.Write("New category name: "); string name = ReadRequired("Category name");
	Console.Write("Description (optional): "); string? description = Console.ReadLine();
	Console.Write("Parent category (Enter for root): "); string? parent = Console.ReadLine();

	inventory.AddCategory(name, description ?? "", string.IsNullOrWhiteSpace(parent) ? null : parent.Trim());
	Console.WriteLine("Category added.");
}

// Start at each root and display its descendants as an indented tree.
static void ShowCategories(Inventory inventory)
{
	if (inventory.RootCategories.Count == 0)
	{
		Console.WriteLine("No categories.");
		return;
	}

	foreach (var root in inventory.RootCategories)
		PrintCategoryNames(root);
}

// Print an at-a-glance report generated by the service layer, keeping report logic out of the menu.
static void ShowStockReport(Inventory inventory)
{
	Console.WriteLine(ReportBuilder.BuildStockReport(inventory));
}

// Show the nested CategorySummary values for each root and all descendants.
static void ShowCategorySummaries(Inventory inventory)
{
	if (inventory.RootCategories.Count == 0)
	{
		Console.WriteLine("No categories.");
		return;
	}

	foreach (var root in inventory.RootCategories)
		PrintCategoryTree(root);
}

// Print only category names for the basic tree view; the summaries menu adds counts and descriptions.
static void PrintCategoryNames(Category node, int indent = 0)
{
	Console.WriteLine(new string(' ', indent * 2) + node.Name);
	foreach (var child in node.SubCategories)
		PrintCategoryNames(child, indent + 1);
}

// Recursion mirrors the parent-child structure; indentation makes each hierarchy level visible.
static void PrintCategoryTree(Category node, int indent = 0)
{
	Console.WriteLine(new string(' ', indent * 2) + node.GetSummary());
	foreach (var child in node.SubCategories)
		PrintCategoryTree(child, indent + 1);
}

// Remove a product by ID; Inventory reports missing IDs and raises the save notification on success.
static void RemoveProductFlow(Inventory inventory)
{
	Console.Write("Product Id to remove: "); int id = int.Parse(Console.ReadLine() ?? "", CultureInfo.InvariantCulture);
	inventory.RemoveProduct(id);
	Console.WriteLine("Product removed.");
}

// Repeat required text prompts until a non-whitespace value is provided.
static string ReadRequired(string label)
{
	while (true)
	{
		Console.Write($"{label}: ");
		string? value = Console.ReadLine();
		if (!string.IsNullOrWhiteSpace(value))
			return value.Trim();
		Console.WriteLine($"{label} cannot be empty. Try again.");
	}
}
