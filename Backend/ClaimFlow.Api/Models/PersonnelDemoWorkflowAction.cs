namespace ClaimFlow.Api.Models;

public class PersonnelDemoWorkflowAction
{
    public Guid ClaimId { get; set; }

    public Guid? ComponentId { get; set; }

    public Guid ActorId { get; set; }

    public string ActorRole { get; set; } = "";

    public string Action { get; set; } = "";

    public string Reason { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}