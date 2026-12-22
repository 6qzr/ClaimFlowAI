namespace ClaimFlow.Api.DTOs;

public record CategoryRequest(string Code, string Name, bool IsActive = true);

public record ChecklistRuleRequest(int MinFiles, int MaxFiles, string? Alternative);

public record RoutingRuleRequest(string DepartmentCode);
