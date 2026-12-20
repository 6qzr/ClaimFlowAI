namespace ClaimFlow.Api.Services;

public record DocumentRule(string DocumentTypeCode, int MinFiles, int MaxFiles);

// BR-DOC-01: the documents each claim category needs, with the codes from T5's contract.
// Kept in code until T5's document_rule table exists; then the checklist reads it from there.
public static class DocumentRules
{
    private static readonly DocumentRule PoliceReport = new("police_report", 1, 1);
    private static readonly DocumentRule IncidentReport = new("incident_report", 1, 1);
    private static readonly DocumentRule DrivingLicence = new("driving_licence", 1, 1);
    private static readonly DocumentRule Registration = new("vehicle_registration", 1, 1);
    private static readonly DocumentRule DamagePhotos = new("damage_photo", 2, 10);
    private static readonly DocumentRule RepairEstimate = new("repair_estimate", 1, 1);
    private static readonly DocumentRule ServiceReceipt = new("service_receipt", 1, 1);

    // "Other / uncertain" is missing on purpose: a supervisor defines that checklist.
    public static readonly IReadOnlyDictionary<string, DocumentRule[]> ByCategory = new Dictionary<string, DocumentRule[]>
    {
        ["own_damage"] = [PoliceReport, DrivingLicence, Registration, DamagePhotos],
        ["third_party_damage"] = [PoliceReport, DrivingLicence, Registration, DamagePhotos],
        ["windscreen"] = [DamagePhotos, Registration, RepairEstimate],
        ["fire"] = [IncidentReport, Registration, DamagePhotos],
        ["theft"] = [PoliceReport, Registration],
        ["flood"] = [IncidentReport, Registration, DamagePhotos],
        ["roadside"] = [ServiceReceipt, Registration],
    };
}
