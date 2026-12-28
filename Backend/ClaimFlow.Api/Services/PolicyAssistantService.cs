using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Services;

// The policy assistant (docs/design/t2-policy-assistant.md). The policy comes from the session
// (BR-ID-01, BR-ID-02), never from trust in the request: a policyId the session can't see is
// treated as not existing. The AI explains the policy; it never decides a claim.
public class PolicyAssistantService(ClaimFlowContext db, ICurrentCustomer customer, ICustomerVehicles scope, IPolicyAdvisor advisor, TimeProvider clock)
{
    public const int MaxQuestionLength = 500;
    public const string Unavailable = "I can't answer policy questions right now. You can still report your incident.";

    public enum Outcome { Ok, BadQuestion, ChoosePolicy, NotFound }

    public async Task<(Outcome, PolicyAnswerResponse?)> AskAsync(string? question, Guid? policyId)
    {
        question = question?.Trim();
        if (string.IsNullOrEmpty(question) || question.Length > MaxQuestionLength)
        {
            return (Outcome.BadQuestion, null);
        }

        var visible = await scope.ListPolicyIdsAsync();
        Guid chosen;
        if (policyId is { } id)
        {
            if (!visible.Contains(id))
            {
                return (Outcome.NotFound, null);
            }
            chosen = id;
        }
        else if (visible.Count == 1)
        {
            chosen = visible[0];
        }
        else
        {
            return (visible.Count == 0 ? Outcome.NotFound : Outcome.ChoosePolicy, null);
        }

        var policy = await db.Policies.SingleAsync(p => p.Id == chosen);
        var versions = await db.PolicyVersions.Where(v => v.PolicyId == chosen).ToListAsync();
        var muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), muscat).DateTime);
        // Today's version; if none, the latest one, which says the policy isn't in force (BR-POL-03).
        var current = versions.FirstOrDefault(v => v.StartDate <= today && today <= v.EndDate);
        var version = current ?? versions.MaxBy(v => v.VersionNumber);
        if (version == null)
        {
            return (Outcome.NotFound, null);
        }
        var inForce = current != null && current.Status is not ("lapsed" or "cancelled");

        var advice = await advisor.AskAsync(question,
            new PolicyFacts(version.ProductCode, inForce, version.StartDate, version.EndDate, version.InsuredValue));

        var response = advice == null
            ? new PolicyAnswerResponse("unavailable", Unavailable, [], policy.PolicyNumber, version.ProductCode)
            : new PolicyAnswerResponse(advice.Status, advice.Answer,
                advice.Citations.Select(c => new PolicyCitation(c.Clause, c.Title, c.Quote)).ToList(),
                policy.PolicyNumber, version.ProductCode);

        db.PolicyQuestions.Add(new PolicyQuestion
        {
            Subject = customer.Id,
            PolicyId = chosen,
            Question = question,
            Status = response.Status,
            Answer = response.Answer,
            CitedChunkIds = advice?.Citations.Select(c => c.ChunkId).ToList() ?? [],
            Model = advice?.Model,
            AskedAt = clock.GetUtcNow(),
        });
        await db.SaveChangesAsync();
        return (Outcome.Ok, response);
    }
}
