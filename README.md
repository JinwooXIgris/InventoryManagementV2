# Inventory Management System v2

## Introduction

A layered console application built in C# for managing store inventory. Products and nested product categories are held in memory, persisted automatically to plain-text files whenever data changes, and restored on startup. Users interact through a numbered console menu to manage products and stock, browse categories recursively, and generate stock reports.

The goal of this project was to practice object-oriented design, generics, file streams, and exception handling while keeping models, storage, and the console boundary cleanly separated.

## Project Structure

```text
InventoryManagementV2/
├── Models/
│   ├── StockStatus.cs
│   ├── Product.cs
│   ├── Category.cs
│   └── Inventory.cs
├── Storage/
│   ├── StorageException.cs
│   ├── TextRepository.cs
│   └── InventoryStorage.cs
├── Services/
│   ├── IdGenerator.cs
│   ├── StorageConfig.cs
│   └── ReportBuilder.cs
├── Program.cs
├── data/                       (runtime output, git-ignored)
│   ├── products.txt
│   └── categories.txt
└── .gitignore
```

## Features

- **Validated domain models** — `Product` validates ID, name, category, price, and quantity, includes a nested `ProductSpec` struct for weight and minimum stock threshold, and calculates stock status (`Discontinued`, `OutOfStock`, `LowStock`, `InStock`).
- **Hierarchical categories** — `Category` supports nested subcategories, rejects null, self-parenting, and case-insensitive duplicate names, and produces a nested `CategorySummary` with direct and total descendant counts via recursion.
- **Encapsulated inventory core** — `Inventory` exposes products and root categories as read-only views, validates all mutations, supports recursive category lookup and stock-status filtering, and raises a `Changed` notification after successful changes.
- **Automatic persistence** — `Inventory` loads saved data on startup, and `InventoryStorage` subscribes to `Changed` to save immediately on every user-facing mutation. Loading restores data silently without triggering redundant saves.
- **Generic resilient file storage** — `TextRepository<T>` uses caller-supplied serialization delegates, creates missing directories, writes to a temporary file before replacing the destination, and cleans up the temporary file if writing fails.
- **Corrupt-data tolerance** — Missing files return an empty list; blank lines are skipped; malformed records and duplicate IDs produce warnings and are skipped so valid records later in the file still load; file-level I/O and access errors are wrapped in `StorageException`.
- **Interactive menu & error isolation** — `Program.cs` handles validation, format, storage, and unexpected errors per operation so the session continues, resets console color in `finally`, prints a timestamped completion message (except on exit), and exits cleanly on option `0`.
- **Reusable reporting** — `ReportBuilder` provides a generic `FormatTable<T>()` helper and builds a stock report with status counts, total inventory value, and a low/out-of-stock alert table.

## Menu Options

| Option | Action |
|---|---|
| `1` | Add product |
| `2` | List products |
| `3` | Adjust stock |
| `4` | Add category |
| `5` | Show categories |
| `6` | Remove product |
| `7` | Stock report |
| `8` | Category summaries |
| `0` | Exit |

## How to Run

**Prerequisites:** [.NET SDK](https://dotnet.microsoft.com/download) installed on your machine.

1. Clone the repository:
   ```bash
   git clone git@github.com:JinwooXIgris/InventoryManagementSystemV2.git
   cd InventoryManagementSystemV2
   ```

2. Run the program:
   ```bash
   dotnet run
   ```

3. Follow the numbered menu prompts. Data is saved automatically to `data/products.txt` and `data/categories.txt` whenever you make a change.

## Example Output

### 1. Startup, Empty Product List, and Missing-Category Validation

Shows startup loading, the numbered menu, listing products when none exist, and adding a product (`Claw Hammer`) before its category exists — caught cleanly as `Invalid operation: Category 'Hardware' does not exist.`

![Inventory Management System Version 2 example output](./screenshots/example-output1.png)

### 2. Empty Category List and Adding a Root Category

Shows `No categories.` when the store is empty, then adding the root category `Hardware` with description `Tools`.

![Inventory Management System Version 2 example output](./screenshots/example-output2.png)

### 3. Product Input Format Error and Successful Product Addition

Shows an invalid price entry (`3/78`) caught as an input format error without crashing the loop, followed by successfully adding `Claw Hammer` to `Hardware` with price `3.21`, quantity `2`, and minimum stock threshold `3`.

![Inventory Management System Version 2 example output](./screenshots/example-output3.png)

### 4. Product Listing and Stock Status Report

Shows `Claw Hammer` listed with `LowStock` status, followed by the stock report displaying status counts, total inventory value (`6.42`), and the low/out-of-stock alert table.

![Inventory Management System Version 2 example output](./screenshots/example-output4.png)

## Skills Demonstrated

By completing this project, I practiced and demonstrated:

- **Classes, access modifiers, and encapsulation** — Using private fields, validated properties, constructors with `this`, and read-only collection views (`IReadOnlyList<T>`, `IReadOnlyCollection<T>`).
- **Structs, enums, and nested types** — Defining `StockStatus` enum, nested `Product.ProductSpec` struct, and nested `Category.CategorySummary` class.
- **Static classes and members** — Using a static `IdGenerator` with loaded-ID synchronization and a static `StorageConfig`.
- **Generics** — Building a reusable `TextRepository<T>` with serialization delegates and working with `List<T>`, `Dictionary<TKey,TValue>`, `IEnumerable<T>`, and `IReadOnlyList<T>`.
- **Streams and text file I/O** — Reading and writing text files with `StreamReader` / `StreamWriter` inside `using` blocks, creating missing directories, and replacing via a temporary file.
- **Exception handling** — Creating a custom `StorageException` with file path and inner exception context, catching `IOException` and `UnauthorizedAccessException`, and using `try-catch-finally` to keep the menu running and reset console state.
- **Recursion** — Counting descendants for `CategorySummary` and searching/displaying nested category trees safely.
- **Separation of concerns** — Keeping models free of console I/O, storage free of business rules, and `Program.cs` as the interaction boundary.
- **Incremental Git workflow** — Committing models, persistence, inventory core, menu pipeline, reporting, and hardening in small verifiable steps.

## Self-Reflection

**What went well:** Separating models, storage, and menu code made each layer easy to test independently. Raising `Changed` on mutations while keeping load methods silent kept automatic saving predictable without triggering saves during startup.

**What was harder than expected:** Hardening persistence against real-world file issues. Malformed lines, duplicate IDs, CR/LF in text fields, and exclusive file locks all needed careful handling so valid records still load and a failed save does not corrupt existing data.

**What I'd do differently next time:** Introduce formal automated unit tests earlier instead of relying on disposable data folders and scripted console checks.

**What I want to learn next:** Automated testing frameworks for .NET, and moving this layered structure to a web API with a database.

## Acknowledgments

Built as part of my C# backend learning path.