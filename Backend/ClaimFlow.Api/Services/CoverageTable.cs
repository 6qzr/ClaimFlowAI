namespace ClaimFlow.Api.Services;

// Which claim categories each product covers, copied from BR-COV-02 in
// docs/product/assumed-business-rules.md. Only covered or not: limits and excesses are shown
// by whoever owns the full coverage view. Until a shared coverage table exists, this is the one
// place to change when the product owner changes BR-COV-02.
public static class CoverageTable
{
    private static readonly Dictionary<string, string[]> Covered = new()
    {
        ["basic"] = ["third_party_damage"],
        ["standard"] = ["third_party_damage", "fire", "theft"],
        ["comprehensive"] = ["third_party_damage", "own_vehicle_damage", "windscreen", "fire", "theft", "flood"],
        ["premium"] = ["third_party_damage", "own_vehicle_damage", "windscreen", "fire", "theft", "flood", "roadside_assistance"],
    };

    // The chosen categories this product doesn't cover. "Other / uncertain" is never listed:
    // it has no automatic coverage view and always goes to a person (BR-COV-03). An unknown
    // product lists nothing, because guessing would be worse than saying nothing.
    public static List<string> NotCovered(string productCode, IEnumerable<string> categoryCodes) =>
        Covered.TryGetValue(productCode, out var covered)
            ? categoryCodes.Where(c => c != IncidentService.OtherUncertain && !covered.Contains(c)).ToList()
            : [];
}
