namespace ClaimFlow.Api.Models;

public class PersonnelDemoWorkflowState
{
    // Store the current claim statuses
    public Dictionary<Guid, string> ClaimStatuses { get; } = new();

    // Store the current component statuses
    public Dictionary<Guid, string> ComponentStatuses { get; } = new();

    // Store escalated claims
    public HashSet<Guid> EscalatedClaims { get; } = new();

    // Store new department assignments
    public List<ClaimAssignment> DepartmentAssignments { get; } = new();

    // Store workflow action history
    public List<PersonnelDemoWorkflowAction> Actions { get; } = new();

    // Protect changes from concurrent requests
    public object SyncRoot { get; } = new();
}