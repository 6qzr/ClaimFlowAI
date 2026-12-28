using System.Globalization;
using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Enums;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// The incident draft: start it, resume it, save what the customer says.
// Every method returns null when the draft doesn't exist OR belongs to someone else,
// so the controller answers 404 in both cases and never reveals another customer's draft.
// IDs are left to EF Core: it generates a Guid when a new row is added. Setting one by hand
// on a child of a loaded claim makes EF think the row already exists and UPDATE it.
public class IncidentService(IIncidentRepository drafts, ICurrentCustomer customer, ICustomerVehicles garage)
{
    // The facts BR-INC-06 needs before the customer can leave the draft.
    public static readonly string[] FactNames = ["incident_date", "location", "description"];

    // BR-INC-01: a draft expires after 30 days without activity. Until the clean-up job
    // deletes expired drafts, they are treated as gone: they can't be resumed or changed.
    public const int ExpiryDays = 30;

    private static DateTimeOffset ActiveSince() => DateTimeOffset.UtcNow.AddDays(-ExpiryDays);

    // BR-INC-02 and BR-INC-09: the incident date is a real date written YYYY-MM-DD (the web app
    // resolves "yesterday" and asks the customer to confirm it) and it can't be after today.
    // Returns why the value is refused, or null when it is fine.
    public static string? IncidentDateProblem(string value, DateOnly today)
    {
        if (!DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return "The incident date must be a real date written YYYY-MM-DD.";
        }
        return date > today ? "The incident date can't be after today." : null;
    }

    // Today in Oman, wherever the server runs (BR-INC-02).
    public static DateOnly TodayInMuscat()
    {
        var muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, muscat).DateTime);
    }

    // "Other / uncertain" (BR-COV-03) goes last, so customers look at the clear choices first.
    public const string OtherUncertain = "other_uncertain";

    public async Task<List<CategoryResponse>> ListCategoriesAsync() =>
        (await drafts.ListActiveCategoriesAsync())
            .OrderBy(c => c.Code == OtherUncertain)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Code, c.Name))
            .ToList();

    // BR-INC-06 needs at least one component, and each one must be a category that is switched on.
    // Returns why the list is refused, or null when it is fine.
    public static string? ComponentsProblem(IReadOnlyCollection<string> codes, IEnumerable<string> activeCodes)
    {
        if (codes.Count == 0)
        {
            return "Choose at least one thing that was damaged.";
        }
        var unknown = codes.Except(activeCodes).ToList();
        return unknown.Count > 0 ? $"Unknown claim category: {string.Join(", ", unknown)}." : null;
    }

    public async Task<DraftResponse> CreateDraftAsync()
    {
        var now = DateTimeOffset.UtcNow;
        var claim = new Claim
        {
            Status = ClaimStatus.Draft,
            ReporterId = customer.Id,
            PolicyId = customer.PolicyId,
            CreatedAt = now,
            LastActivityAt = now,
        };

        // Every fact starts Unknown with no value: the system never guesses (BR-INC-03).
        foreach (var name in FactNames)
        {
            claim.Facts.Add(new IncidentFact
            {
                Name = name,
                State = FactState.Unknown,
                Source = FactSource.Customer,
            });
        }

        drafts.Add(claim);
        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    public async Task<DraftResponse?> GetDraftAsync(Guid id)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        return claim == null ? null : ToResponse(claim);
    }

    // The customer's open drafts, so the web app can offer to continue one.
    public async Task<List<DraftSummary>> ListDraftsAsync()
    {
        var claims = await drafts.ListOwnDraftsAsync(customer.Id, ActiveSince());
        return claims
            .Select(c => new DraftSummary(
                c.Id,
                c.PolicyId,
                c.CreatedAt,
                c.LastActivityAt,
                c.Facts.SingleOrDefault(f => f.Name == "description")?.Value))
            .ToList();
    }

    public async Task<DraftResponse?> AddMessageAsync(Guid id, string text)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        claim.Messages.Add(new IncidentMessage
        {
            Seq = claim.Messages.Count == 0 ? 1 : claim.Messages.Max(m => m.Seq) + 1,
            Author = MessageAuthor.Customer,
            Text = text.Trim(),
            CreatedAt = now,
        });
        claim.LastActivityAt = now; // BR-INC-01: activity keeps the draft alive

        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    public async Task<DraftResponse?> SetFactAsync(Guid id, string name, string? value)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        var fact = claim?.Facts.SingleOrDefault(f => f.Name == name);
        if (claim == null || fact == null)
        {
            return null;
        }

        // A value the customer typed is confirmed; an empty one goes back to Unknown.
        var clear = string.IsNullOrWhiteSpace(value);
        fact.Value = clear ? null : value!.Trim();
        fact.State = clear ? FactState.Unknown : FactState.Confirmed;
        fact.Source = FactSource.Customer;
        fact.SourceText = null;
        claim.LastActivityAt = DateTimeOffset.UtcNow;
        if (name == "incident_date")
        {
            await RecheckPolicyAsync(claim);
        }

        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    // Replaces the draft's components with this list (BR-INC-04). A category chosen twice is kept
    // once; components still chosen keep their row, so later references to them stay valid.
    public async Task<DraftResponse?> SetComponentsAsync(Guid id, IReadOnlyCollection<string> codes)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null)
        {
            return null;
        }

        var wanted = codes.Distinct().ToList();
        claim.Components.RemoveAll(c => !wanted.Contains(c.CategoryCode));
        var now = DateTimeOffset.UtcNow;
        foreach (var code in wanted.Where(code => claim.Components.All(c => c.CategoryCode != code)))
        {
            claim.Components.Add(new ClaimComponent { CategoryCode = code, Status = ComponentStatus.Confirmed, CreatedAt = now });
        }
        claim.LastActivityAt = now;

        // BR-INC-08: remember which suggested codes the customer kept, to judge the AI later.
        if (await drafts.FindLatestSuggestionAsync(claim.Id) is { } suggestion)
        {
            suggestion.Accepted = suggestion.Scores
                .Where(s => s.Confidence >= suggestion.Threshold && wanted.Contains(s.Code))
                .Select(s => s.Code)
                .ToList();
        }

        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    // After Option A sign-in the customer chooses which of their policies the claim is under.
    // Null when the draft isn't theirs OR the session may not see that policy, so the
    // controller answers 404 in both cases and never confirms that a policy id exists.
    public async Task<DraftResponse?> SetPolicyAsync(Guid id, Guid policyId)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null || !await customer.CanSeePolicyAsync(policyId))
        {
            return null;
        }

        claim.PolicyId = policyId;
        claim.LastActivityAt = DateTimeOffset.UtcNow;
        await RecheckPolicyAsync(claim);

        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    // Which car it was. Null when the draft isn't theirs OR they may not see that car, so the
    // controller answers 404 in both cases and never confirms that a car exists.
    public async Task<DraftResponse?> SetVehicleAsync(Guid id, Guid vehicleId)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null || !(await garage.ListVehicleIdsAsync()).Contains(vehicleId))
        {
            return null;
        }

        claim.VehicleId = vehicleId;
        claim.LastActivityAt = DateTimeOffset.UtcNow;
        await RecheckPolicyAsync(claim);

        await drafts.SaveChangesAsync();
        return ToResponse(claim);
    }

    // BR-INC-05: an open claim within 2 days of the incident date, on the same car, may be the same
    // incident. The window is the PO's open question 3 in assumed-business-rules.md.
    public const int DuplicateWindowDays = 2;

    // The customer's other open claims that may be the same incident (BR-INC-05). Only their own:
    // a customer never sees another customer's claims, so a duplicate reported by someone else is
    // left for staff to spot. Null when the draft isn't theirs; empty while the date is unknown.
    // The alert only advises: the customer can always carry on.
    public async Task<List<PossibleDuplicateResponse>?> FindPossibleDuplicatesAsync(Guid id)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null)
        {
            return null;
        }
        if (IncidentDate(claim) is not { } date)
        {
            return [];
        }

        var others = (await drafts.ListOwnOpenClaimsAsync(customer.Id, ActiveSince()))
            .Where(c => c.Id != claim.Id)
            .Select(c => (Claim: c, Date: IncidentDate(c)))
            .Where(x => x.Date is { } d && Math.Abs(d.DayNumber - date.DayNumber) <= DuplicateWindowDays)
            .ToList();
        if (others.Count == 0)
        {
            return [];
        }

        var policyIds = others.Select(x => x.Claim.PolicyId).Append(claim.PolicyId)
            .OfType<Guid>().Distinct().ToList();
        var versions = await drafts.ListPolicyVersionsAsync(policyIds);
        var car = claim.VehicleId ?? CarOn(versions, claim.PolicyId, date);

        return others
            .Where(x => SameCar(car, x.Claim.VehicleId ?? CarOn(versions, x.Claim.PolicyId, x.Date!.Value)))
            .OrderBy(x => Math.Abs(x.Date!.Value.DayNumber - date.DayNumber))
            .Select(x => new PossibleDuplicateResponse(
                x.Claim.Id,
                x.Claim.Status.ToString(),
                x.Claim.Reference,
                x.Date!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.Claim.Facts.SingleOrDefault(f => f.Name == "description")?.Value))
            .ToList();
    }

    // The chosen components the policy may not cover, by the product in force on the incident date
    // (BR-POL-02). Only a warning: the customer can still send them, and a person decides (BR-COV-06).
    // Null when the draft isn't theirs.
    public async Task<CoverageResponse?> CheckCoverageAsync(Guid id)
    {
        var claim = await drafts.FindOwnDraftAsync(id, customer.Id, ActiveSince());
        if (claim == null)
        {
            return null;
        }
        if (claim.PolicyId is not { } policyId || IncidentDate(claim) is not { } date)
        {
            return new CoverageResponse(null, []);
        }

        // No version that day is already flagged for a person (BR-POL-03); no product to compare.
        var version = (await drafts.ListPolicyVersionsAsync([policyId]))
            .FirstOrDefault(v => v.StartDate <= date && date <= v.EndDate);
        return version == null
            ? new CoverageResponse(null, [])
            : new CoverageResponse(version.ProductCode, CoverageTable.NotCovered(version.ProductCode, claim.Components.Select(c => c.CategoryCode)));
    }

    // The car a claim is about: the one on the policy version in force that day, or on the policy's
    // latest version when none was (BR-POL-03). Null while the claim has no policy yet (Option A).
    private static Guid? CarOn(List<PolicyVersion> versions, Guid? policyId, DateOnly date)
    {
        var ofPolicy = versions.Where(v => v.PolicyId == policyId).ToList();
        var version = ofPolicy.FirstOrDefault(v => v.StartDate <= date && date <= v.EndDate)
                      ?? ofPolicy.MaxBy(v => v.VersionNumber);
        return version?.VehicleId;
    }

    // The car a claim is about: the one the customer chose, else the one on its policy (see CarOn).
    // A car that isn't known yet may be the same one: a wrong alert costs the customer one tap,
    // a missed duplicate costs a second payout.
    private static bool SameCar(Guid? a, Guid? b) => a == null || b == null || a == b;

    private static DateOnly? IncidentDate(Claim claim) =>
        DateOnly.TryParseExact(claim.Facts.SingleOrDefault(f => f.Name == "incident_date")?.Value, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    // BR-POL-02: once the incident date is confirmed, the version in force that day decides.
    // After Option A the chosen car decides which policy that is, so a new date can mean another
    // policy. A car with no policy at all is flagged for a person, never blocked (BR-POL-03).
    // A date or car that isn't known yet means nothing to check yet.
    private async Task RecheckPolicyAsync(Claim claim)
    {
        var date = IncidentDate(claim);
        if (customer.PolicyId == null && claim.VehicleId is { } car)
        {
            claim.PolicyId = await PolicyForCarAsync(car, date);
        }

        claim.PolicyFlag = date is not { } incidentDate ? null
            : claim.PolicyId is { } policyId ? await customer.PolicyFlagOnAsync(policyId, incidentDate)
            : claim.VehicleId != null ? SessionCustomer.NoActivePolicy
            : null;
    }

    // Of the policies the customer may see, the one with this car on the incident date; else the
    // one that had it most recently, so the flag can say the policy wasn't in force that day.
    private async Task<Guid?> PolicyForCarAsync(Guid car, DateOnly? date)
    {
        var versions = (await drafts.ListPolicyVersionsAsync(await garage.ListPolicyIdsAsync()))
            .Where(v => v.VehicleId == car)
            .ToList();
        var version = versions.FirstOrDefault(v => date is { } d && v.StartDate <= d && d <= v.EndDate)
                      ?? versions.MaxBy(v => v.EndDate);
        return version?.PolicyId;
    }

    private static DraftResponse ToResponse(Claim claim) => new(
        claim.Id,
        claim.Status.ToString(),
        claim.PolicyId,
        claim.PolicyFlag,
        claim.CreatedAt,
        claim.LastActivityAt,
        claim.Facts
            .OrderBy(f => Array.IndexOf(FactNames, f.Name))
            .Select(f => new FactResponse(f.Name, f.Value, f.State.ToString(), f.Source.ToString(), f.SourceText))
            .ToList(),
        claim.Messages
            .OrderBy(m => m.Seq)
            .Select(m => new MessageResponse(m.Seq, m.Author.ToString(), m.Text, m.CreatedAt))
            .ToList(),
        claim.Components
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.CategoryCode)
            .Select(c => c.CategoryCode)
            .ToList(),
        claim.VehicleId);
}
