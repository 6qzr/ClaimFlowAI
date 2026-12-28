namespace ClaimFlow.Api.Services;

// Represents a business workflow rule violation.
public class WorkflowConflictException(string message)
    : Exception(message)
{
}