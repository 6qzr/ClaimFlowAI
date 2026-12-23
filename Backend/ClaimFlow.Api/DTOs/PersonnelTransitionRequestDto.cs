namespace ClaimFlow.Api.DTOs;

public class PersonnelTransitionRequestDto
{
    // The action requested by the supervisor
    public string Action { get; set; } = "";

    // The reason for performing the action
    public string Reason { get; set; } = "";
}