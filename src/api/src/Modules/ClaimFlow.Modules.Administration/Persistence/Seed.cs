namespace ClaimFlow.Modules.Administration.Persistence;

/// <summary>Starting configuration from docs/product/assumed-business-rules.md (ASSUMED v0.1).</summary>
internal static class Seed
{
    // BR-WF-03
    public static readonly Department[] Departments =
    [
        new() { Code = "vehicle_assessment", Name = "Vehicle assessment" },
        new() { Code = "third_party_review", Name = "Third-party review" },
        new() { Code = "special_investigation", Name = "Special investigation" },
        new() { Code = "roadside_service", Name = "Roadside service" },
        new() { Code = "general_review", Name = "General review" },
    ];

    // BR-COV-01
    public static readonly Product[] Products =
    [
        new() { Code = "basic", Name = "Basic" },
        new() { Code = "standard", Name = "Standard" },
        new() { Code = "comprehensive", Name = "Comprehensive" },
        new() { Code = "premium", Name = "Premium" },
    ];

    // Codes shared with T2's incident design.
    public static readonly ClaimCategory[] Categories =
    [
        new() { Code = "own_vehicle_damage", Name = "Own vehicle damage" },
        new() { Code = "third_party_damage", Name = "Third-party damage" },
        new() { Code = "windscreen", Name = "Windscreen" },
        new() { Code = "fire", Name = "Fire" },
        new() { Code = "theft", Name = "Theft" },
        new() { Code = "flood", Name = "Flood" },
        new() { Code = "roadside_assistance", Name = "Roadside assistance" },
        new() { Code = "other_uncertain", Name = "Other / uncertain" },
    ];

    public static readonly DocumentType[] DocumentTypes =
    [
        new() { Code = "incident_or_police_report", Name = "Incident or police report" },
        new() { Code = "incident_report", Name = "Incident report" },
        new() { Code = "police_report", Name = "Police report" },
        new() { Code = "driving_licence", Name = "Driving licence" },
        new() { Code = "vehicle_registration", Name = "Vehicle registration" },
        new() { Code = "damage_photo", Name = "Damage photograph" },
        new() { Code = "repair_estimate", Name = "Repair estimate" },
        new() { Code = "service_receipt", Name = "Service receipt" },
    ];

    // BR-DOC-01 and BR-DOC-02. "other_uncertain" has none: the supervisor defines its checklist.
    // Open questions for the PO: the windscreen photo minimum (2 here, per BR-DOC-02; BR-DOC-01
    // says "photograph") and non-photo maximums (1 here).
    public static readonly DocumentRule[] DocumentRules =
    [
        .. Rules("own_vehicle_damage", "incident_or_police_report", "driving_licence", "vehicle_registration"),
        Photos("own_vehicle_damage", 2),
        .. Rules("third_party_damage", "incident_or_police_report", "driving_licence", "vehicle_registration"),
        Photos("third_party_damage", 2),
        .. Rules("windscreen", "vehicle_registration", "repair_estimate"),
        Photos("windscreen", 2),
        .. Rules("fire", "incident_report", "vehicle_registration"),
        Photos("fire", 2),
        .. Rules("theft", "police_report", "vehicle_registration"),
        .. Rules("flood", "incident_report", "vehicle_registration"),
        Photos("flood", 2),
        .. Rules("roadside_assistance", "service_receipt", "vehicle_registration"),
    ];

    // BR-WF-03
    public static readonly RoutingRule[] RoutingRules =
    [
        Route(1, "own_vehicle_damage", null, "vehicle_assessment"),
        Route(2, "windscreen", null, "vehicle_assessment"),
        Route(3, "fire", null, "vehicle_assessment"),
        Route(4, "flood", null, "vehicle_assessment"),
        Route(5, "third_party_damage", null, "third_party_review"),
        Route(6, "theft", null, "special_investigation"),
        Route(7, "roadside_assistance", null, "roadside_service"),
        Route(8, "other_uncertain", null, "general_review"),
        Route(9, null, "suspicious_evidence", "special_investigation"),
        Route(10, null, "policy_verification_pending", "general_review"),
        Route(11, null, "inconsistent_evidence", "special_investigation"),
    ];

    public static readonly Setting[] Settings =
    [
        new() { Key = "escalation.unassigned_working_days", Value = "1" },   // BR-WF-04
        new() { Key = "escalation.review_working_days", Value = "2" },       // BR-WF-04
        new() { Key = "calendar.working_days", Value = "sun,mon,tue,wed,thu" },
        new() { Key = "info_request.max_days", Value = "14" },               // BR-WF-05
        new() { Key = "info_request.reminder_day", Value = "7" },            // BR-WF-05
        new() { Key = "notification.max_retries", Value = "3" },             // BR-NOT-02
        new() { Key = "upload.max_file_mb", Value = "10" },                  // BR-DOC-02
        new() { Key = "upload.max_files_per_claim", Value = "25" },          // BR-DOC-02
        new() { Key = "upload.allowed_types", Value = "pdf,jpeg,png" },      // BR-DOC-02
        new() { Key = "classification.min_confidence", Value = "0.6" },      // BR-INC-08
    ];

    private static IEnumerable<DocumentRule> Rules(string category, params string[] types) =>
        types.Select(type => new DocumentRule
            { CategoryCode = category, DocumentTypeCode = type, MinFiles = 1, MaxFiles = 1 });

    private static DocumentRule Photos(string category, int min) =>
        new() { CategoryCode = category, DocumentTypeCode = "damage_photo", MinFiles = min, MaxFiles = 10 };

    // Fixed ids, so a new migration does not see the seed rows as changed.
    private static RoutingRule Route(int n, string? category, string? flag, string department) =>
        new() { Id = new Guid(n, 0, 0, new byte[8]), CategoryCode = category, Flag = flag, DepartmentCode = department };
}
