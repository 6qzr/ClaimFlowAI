using ClaimFlow.Modules.Administration.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Db = ClaimFlow.Modules.Administration.Persistence.AdministrationDbContext;

namespace ClaimFlow.Modules.Administration.Endpoints;

public sealed record CodedRequest(string? Code, string? Name, bool IsActive = true);
public sealed record UserRequest(string? Username, string? DisplayName, string? Role, string? DepartmentCode, bool IsActive = true);
public sealed record FilesRequest(int MinFiles, int MaxFiles);
public sealed record RouteRequest(string? DepartmentCode);
public sealed record SettingRequest(string? Value);

// shortcut: no role checks yet, add the administrator policy when the token service (foundation task 2.7) exists.
internal static class ConfigurationEndpoints
{
    public static void MapConfiguration(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCoded<Department>("/departments");
        endpoints.MapCoded<Product>("/products");
        endpoints.MapCoded<ClaimCategory>("/categories");
        endpoints.MapUsers();
        endpoints.MapRules();
    }

    private static void MapCoded<T>(this IEndpointRouteBuilder endpoints, string path) where T : CodedEntity, new()
    {
        endpoints.MapGet(path, (Db db) => db.Set<T>().OrderBy(x => x.Code).ToListAsync());

        endpoints.MapPost(path, async (CodedRequest request, Db db) =>
        {
            if (!Rules.IsCode(request.Code)) return Invalid("code", "Use lowercase letters, digits and underscores.");
            if (string.IsNullOrWhiteSpace(request.Name)) return Invalid("name", "Name is required.");
            if (await db.Set<T>().FindAsync(request.Code) is not null) return Duplicate("code");

            var item = new T { Code = request.Code!, Name = request.Name, IsActive = request.IsActive };
            db.Add(item);
            await db.SaveChangesAsync();
            return Results.Created($"/api/admin{path}/{item.Code}", item);
        });

        // The code never changes and rows are never deleted: other modules store the code.
        endpoints.MapPut(path + "/{code}", async (string code, CodedRequest request, Db db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name)) return Invalid("name", "Name is required.");
            if (await db.Set<T>().FindAsync(code) is not { } item) return Results.NotFound();

            // BR-WF-03: claims must not be routed to a department that is switched off.
            if (item is Department && !request.IsActive && await db.RoutingRules.AnyAsync(r => r.DepartmentCode == code))
                return Conflict("in_use", "Routing rules still send claims to this department.");

            (item.Name, item.IsActive) = (request.Name, request.IsActive);
            await db.SaveChangesAsync();
            return Results.Ok(item);
        });
    }

    private static void MapUsers(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/users", (Db db) => db.StaffUsers.OrderBy(x => x.Username).ToListAsync());
        endpoints.MapPost("/users", (UserRequest request, Db db) => SaveUser(null, request, db));
        endpoints.MapPut("/users/{id:guid}", (Guid id, UserRequest request, Db db) => SaveUser(id, request, db));
    }

    private static async Task<IResult> SaveUser(Guid? id, UserRequest request, Db db)
    {
        if (string.IsNullOrWhiteSpace(request.Username)) return Invalid("username", "Username is required.");
        if (string.IsNullOrWhiteSpace(request.DisplayName)) return Invalid("displayName", "Display name is required.");
        if (!Rules.IsStaffAssignment(request.Role, request.DepartmentCode))
            return Invalid("role", "Unknown role, or the department does not match the role.");
        if (request.DepartmentCode is not null && !await IsActiveDepartment(db, request.DepartmentCode))
            return Invalid("departmentCode", "Unknown or inactive department.");
        if (await db.StaffUsers.AnyAsync(u => u.Username == request.Username && u.Id != id))
            return Duplicate("username");

        var user = id is null ? null : await db.StaffUsers.FindAsync(id);
        if (id is not null && user is null) return Results.NotFound();
        if (user is null)
            db.Add(user = new StaffUser { Id = Guid.NewGuid(), Username = "", DisplayName = "", Role = "" });

        (user.Username, user.DisplayName, user.Role) = (request.Username, request.DisplayName, request.Role!);
        (user.DepartmentCode, user.IsActive) = (request.DepartmentCode, request.IsActive);
        await db.SaveChangesAsync();
        return id is null ? Results.Created($"/api/admin/users/{user.Id}", user) : Results.Ok(user);
    }

    private static void MapRules(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/document-rules", async (string? categories, Db db) =>
        {
            if (categories is null) return Results.Ok(await db.DocumentRules.ToListAsync());

            var codes = categories.Split(',');
            if (await db.ClaimCategories.CountAsync(c => codes.Contains(c.Code)) != codes.Distinct().Count())
                return Invalid("categories", "Unknown category.");
            var rules = await db.DocumentRules.Where(r => codes.Contains(r.CategoryCode)).ToListAsync();
            return Results.Ok(new { documents = Rules.Combine(rules) });
        });

        endpoints.MapPut("/document-rules/{category}/{type}", async (string category, string type, FilesRequest request, Db db) =>
        {
            if (request.MinFiles < 1 || request.MinFiles > request.MaxFiles)
                return Invalid("minFiles", "Need 0 < minFiles <= maxFiles.");
            if (await db.ClaimCategories.FindAsync(category) is null || await db.DocumentTypes.FindAsync(type) is null)
                return Results.NotFound();

            var rule = await db.DocumentRules.FindAsync(category, type);
            if (rule is null) db.Add(rule = new DocumentRule { CategoryCode = category, DocumentTypeCode = type });
            (rule.MinFiles, rule.MaxFiles) = (request.MinFiles, request.MaxFiles);
            await db.SaveChangesAsync();
            return Results.Ok(rule);
        });

        endpoints.MapGet("/routing-rules", (Db db) => db.RoutingRules.ToListAsync());

        endpoints.MapPut("/routing-rules/{id:guid}", async (Guid id, RouteRequest request, Db db) =>
        {
            if (request.DepartmentCode is null || !await IsActiveDepartment(db, request.DepartmentCode))
                return Invalid("departmentCode", "Unknown or inactive department.");
            if (await db.RoutingRules.FindAsync(id) is not { } rule) return Results.NotFound();

            rule.DepartmentCode = request.DepartmentCode;
            await db.SaveChangesAsync();
            return Results.Ok(rule);
        });

        endpoints.MapGet("/settings", (Db db) => db.Settings.OrderBy(x => x.Key).ToListAsync());

        endpoints.MapPut("/settings/{key}", async (string key, SettingRequest request, Db db) =>
        {
            if (await db.Settings.FindAsync(key) is not { } setting) return Results.NotFound();
            if (!Rules.IsSettingValue(key, request.Value)) return Invalid("value", "Wrong type or out of range.");
            if (key is Rules.ReminderDay or Rules.MaxDays)
            {
                var pairedKey = key == Rules.ReminderDay ? Rules.MaxDays : Rules.ReminderDay;
                if (await db.Settings.FindAsync(pairedKey) is not { } other)
                    return Conflict("missing_setting", $"The setting {pairedKey} is missing.");
                if (!Rules.IsReminderInTime(key, request.Value!, other.Value))
                    return Invalid("value", "The reminder day cannot be after the last day for information.");
            }

            (setting.Value, setting.UpdatedAt) = (request.Value!, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
            return Results.Ok(setting);
        });
    }

    private static Task<bool> IsActiveDepartment(Db db, string code) =>
        db.Departments.AnyAsync(d => d.Code == code && d.IsActive);

    private static IResult Invalid(string field, string message) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [field] = [message] },
        extensions: new Dictionary<string, object?> { ["code"] = "validation_failed" });

    private static IResult Duplicate(string field) => Conflict("duplicate", $"That {field} already exists.");

    private static IResult Conflict(string code, string title) => Results.Problem(
        statusCode: StatusCodes.Status409Conflict, title: title,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}
