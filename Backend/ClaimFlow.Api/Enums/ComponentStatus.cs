namespace ClaimFlow.Api.Enums;

// Where a claim component is in its life.
public enum ComponentStatus
{
    Confirmed,
    InDepartment,
    AwaitingInformation,
    Approved,
    Rejected,
    Closed
}