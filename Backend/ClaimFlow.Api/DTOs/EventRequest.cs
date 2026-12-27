namespace ClaimFlow.Api.DTOs;

public record EventRequest(Guid EventId, string Type, Guid ClaimId);
