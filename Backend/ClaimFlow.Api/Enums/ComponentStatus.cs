namespace ClaimFlow.Api.Enums;

// Where a claim component is in its life. T2 creates it Confirmed when the customer chooses it;
// T4 adds the department statuses (InDepartment, Approved, Rejected, Closed) with its workflow.
public enum ComponentStatus
{
    Confirmed,
}
