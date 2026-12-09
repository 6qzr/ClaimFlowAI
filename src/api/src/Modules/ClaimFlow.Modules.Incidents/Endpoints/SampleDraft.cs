namespace ClaimFlow.Modules.Incidents.Endpoints;

/// <summary>
/// The one fixed draft the skeleton endpoints answer with (task 1.2): the design.md sample,
/// a customer on Mon 7 Dec 2026 whose parked car was hit at City Centre Muscat. Synthetic data.
/// Task 2.1 replaces it with real drafts.
/// </summary>
internal static class SampleDraft
{
    public static readonly Guid Id = Guid.Parse("6f1c2b9e-0000-4000-8000-0000000000c1");

    public static readonly DateTimeOffset LastActivityAt = new(2026, 12, 7, 18, 30, 0, TimeSpan.FromHours(4));

    /// <summary>Category codes agreed with T5 on 7 Dec (resolved question 5), until T5's list is read live.</summary>
    public static readonly IReadOnlySet<string> Categories = new HashSet<string>
    {
        "own_vehicle_damage", "third_party_damage", "windscreen", "fire",
        "theft", "flood", "roadside_assistance", "other_uncertain",
    };

    public static readonly IReadOnlyList<FactDto> Facts =
    [
        new("incident_date", "2026-12-06", "extracted", "ai", "Yesterday evening", 0.92),
        new("location", "City Centre Muscat", "extracted", "ai", "at City Centre Muscat", 0.95),
        new("parked_or_moving", "parked", "extracted", "ai", "while it was parked", 0.97),
        new("other_parties", null, "unknown", "ai", null, null),
    ];

    public static readonly IReadOnlyList<SuggestionDto> Suggestions =
    [
        new("own_vehicle_damage", 0.88, "Another car hit the customer's car (parked_or_moving: parked).",
            ["other_parties is unknown"], "offered"),
        new("third_party_damage", 0.81, "Another car was involved in the collision.",
            ["The other driver's details are not given yet"], "offered"),
    ];

    /// <summary>What BR-INC-06 still needs before this draft can leave Draft.</summary>
    public static readonly IReadOnlyList<string> MissingToConfirm = ["incident_date", "description", "components"];

    public static DraftSummary Summary(IReadOnlyList<string>? components = null) =>
        new(Id, "Draft", null, null, Facts, Suggestions, components ?? [], null, LastActivityAt);

    public static TurnResponse Turn() => new(
        Id, "Draft", "ok", Facts,
        "Was that Sunday 6 December? And did you get the other driver's details?",
        ["description", "other_parties"], null);
}
