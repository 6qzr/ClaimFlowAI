namespace ClaimFlow.Api.Services;

// One line of a checklist. Alternative is another document type that completes the line as well,
// for "incident or police report".
public record DocumentRule(string DocumentTypeCode, int MinFiles, int MaxFiles, string? Alternative = null);

// BR-DOC-01: the documents each claim category needs. Category and document codes are the
// agreed ones in docs/design/t5-data-models.md (T2's design, #62).
// Kept in code until T5's document_rule table exists; then the checklist reads it from there.
public static class DocumentRules
{
    private static readonly DocumentRule PoliceReport = new("police_report", 1, 1);
    private static readonly DocumentRule IncidentReport = new("incident_report", 1, 1);
    private static readonly DocumentRule IncidentOrPoliceReport = new("police_report", 1, 1, Alternative: "incident_report");
    private static readonly DocumentRule DrivingLicence = new("driving_licence", 1, 1);
    private static readonly DocumentRule Registration = new("vehicle_registration", 1, 1);
    // 2 to 10 photos (BR-DOC-02). Windscreen asks for "a damage photograph" in BR-DOC-01:
    // still PO question 1 in t5-data-models.md, so it uses the same 2 to 10 for now.
    private static readonly DocumentRule DamagePhotos = new("damage_photo", 2, 10);
    private static readonly DocumentRule RepairEstimate = new("repair_estimate", 1, 1);
    private static readonly DocumentRule ServiceReceipt = new("service_receipt", 1, 1);

    public static readonly IReadOnlyDictionary<string, DocumentRule[]> ByCategory = new Dictionary<string, DocumentRule[]>
    {
        ["own_vehicle_damage"] = [IncidentOrPoliceReport, DrivingLicence, Registration, DamagePhotos],
        ["third_party_damage"] = [IncidentOrPoliceReport, DrivingLicence, Registration, DamagePhotos],
        ["windscreen"] = [DamagePhotos, Registration, RepairEstimate],
        ["fire"] = [IncidentReport, Registration, DamagePhotos],
        ["theft"] = [PoliceReport, Registration],
        ["flood"] = [IncidentReport, Registration, DamagePhotos],
        ["roadside_assistance"] = [ServiceReceipt, Registration],
        // A supervisor defines this checklist, so nothing is listed for it here.
        ["other_uncertain"] = [],
    };
}
