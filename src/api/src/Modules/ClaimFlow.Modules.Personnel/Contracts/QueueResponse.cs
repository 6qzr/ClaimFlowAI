namespace ClaimFlow.Modules.Personnel.Contracts;

public sealed record QueueResponse(
    IReadOnlyList<QueueItemResponse> Items);

public sealed record QueueItemResponse(
    Guid ClaimId,
    string ClaimReference,
    string Status);
