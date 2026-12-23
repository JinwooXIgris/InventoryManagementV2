namespace InventoryManagementV2.Services;

// A single shared counter gives newly created products unique, increasing IDs.
public static class IdGenerator
{
    // Static state belongs to the type itself, so every caller uses the same sequence.
    private static int _nextId = 1;

    // Return the current ID, then advance the counter for the next product.
    public static int NextId() => _nextId++;

    // When loading saved products, move the counter past their IDs to avoid collisions.
    public static void EnsureAtLeast(int usedId)
    {
        if (usedId >= _nextId)
            _nextId = usedId + 1;
    }

    // Reset is useful when starting a fresh inventory or controlling IDs in tests.
    public static void Reset(int start = 1)
    {
        _nextId = start;
    }
}
