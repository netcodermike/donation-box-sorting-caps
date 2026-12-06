using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static object Analyze(JsonElement input)
{
    var capacity = new Dictionary<string, long>(StringComparer.Ordinal);
    var acceptedByCategory = new Dictionary<string, long>(StringComparer.Ordinal);
    foreach (JsonElement rule in input.GetProperty("categories").EnumerateArray())
    {
        string name = RequiredText(rule, "name");
        long cap = rule.GetProperty("cap").GetInt64();
        if (cap < 0 || !capacity.TryAdd(name, cap))
            throw new ArgumentException($"Category {name} has a negative cap or is repeated.");
        acceptedByCategory[name] = 0;
    }

    var ids = new HashSet<string>(StringComparer.Ordinal);
    var allocations = new List<object>();
    long totalAccepted = 0;
    long totalDeferred = 0;
    foreach (JsonElement item in input.GetProperty("donations").EnumerateArray())
    {
        string id = RequiredText(item, "id");
        string category = RequiredText(item, "category");
        long quantity = item.GetProperty("quantity").GetInt64();
        if (quantity <= 0 || !ids.Add(id))
            throw new ArgumentException($"Donation {id} has a nonpositive quantity or is repeated.");

        bool recognized = capacity.TryGetValue(category, out long cap);
        long accepted = 0;
        if (recognized)
        {
            accepted = Math.Min(quantity, cap - acceptedByCategory[category]);
            acceptedByCategory[category] += accepted;
        }
        long deferred = quantity - accepted;
        string? reason = !recognized ? "unknown_category" : deferred > 0 ? "category_cap" : null;
        allocations.Add(new { Id = id, Category = category, Accepted = accepted, Deferred = deferred, DeferralReason = reason });
        totalAccepted = checked(totalAccepted + accepted);
        totalDeferred = checked(totalDeferred + deferred);
    }

    return new
    {
        TotalAccepted = totalAccepted,
        TotalDeferred = totalDeferred,
        Categories = capacity.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => new
        {
            Name = pair.Key,
            Cap = pair.Value,
            Accepted = acceptedByCategory[pair.Key],
            Remaining = pair.Value - acceptedByCategory[pair.Key]
        }).ToArray(),
        Donations = allocations
    };
}
