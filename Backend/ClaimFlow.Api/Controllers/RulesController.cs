using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Controllers;

// TODO: only administrators may change these. There is no sign-in yet.
[ApiController]
[Route("api/admin")]
public class RulesController : ControllerBase
{
    private readonly ClaimFlowContext db;

    public RulesController(ClaimFlowContext context)
    {
        db = context;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories()
    {
        return Ok(await db.ClaimCategories.OrderBy(c => c.Code).ToListAsync());
    }

    [HttpPost("categories")]
    public async Task<IActionResult> AddCategory(CategoryRequest request)
    {
        if (!DepartmentsController.IsValidCode(request.Code) || string.IsNullOrWhiteSpace(request.Name))
        {
            return Problem("A code like windscreen and a name are required.", statusCode: 400);
        }

        if (await db.ClaimCategories.AnyAsync(c => c.Code == request.Code))
        {
            return Problem("This code is already used.", statusCode: 409);
        }

        var category = new ClaimCategory { Code = request.Code, Name = request.Name, IsActive = request.IsActive };
        db.ClaimCategories.Add(category);
        await db.SaveChangesAsync();
        return Created("/api/admin/categories/" + category.Code, category);
    }

    [HttpPut("categories/{code}")]
    public async Task<IActionResult> UpdateCategory(string code, CategoryRequest request)
    {
        var category = await db.ClaimCategories.FindAsync(code);
        if (category == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Problem("A name is required.", statusCode: 400);
        }

        category.Name = request.Name;
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return Ok(category);
    }

    [HttpGet("document-rules")]
    public async Task<IActionResult> DocumentRules()
    {
        return Ok(await db.ChecklistRules.OrderBy(r => r.CategoryCode).ThenBy(r => r.DocumentTypeCode).ToListAsync());
    }

    // Adds the rule, or changes it when it already exists
    [HttpPut("document-rules/{category}/{documentType}")]
    public async Task<IActionResult> SaveDocumentRule(string category, string documentType, ChecklistRuleRequest request)
    {
        if (!await db.ClaimCategories.AnyAsync(c => c.Code == category))
        {
            return NotFound();
        }

        if (!DepartmentsController.IsValidCode(documentType) || !IsValidFileCount(request.MinFiles, request.MaxFiles))
        {
            return Problem("Use a code like police_report, and 1 <= minFiles <= maxFiles.", statusCode: 400);
        }

        var rule = await db.ChecklistRules.FindAsync(category, documentType);
        if (rule == null)
        {
            rule = new ChecklistRule { CategoryCode = category, DocumentTypeCode = documentType };
            db.ChecklistRules.Add(rule);
        }

        rule.MinFiles = request.MinFiles;
        rule.MaxFiles = request.MaxFiles;
        rule.Alternative = request.Alternative;
        await db.SaveChangesAsync();
        return Ok(rule);
    }

    [HttpGet("routing-rules")]
    public async Task<IActionResult> RoutingRules()
    {
        return Ok(await db.RoutingRules.OrderBy(r => r.Code).ToListAsync());
    }

    // Changes the department. A new category can get its first rule here.
    [HttpPut("routing-rules/{code}")]
    public async Task<IActionResult> SaveRoutingRule(string code, RoutingRuleRequest request)
    {
        var rule = await db.RoutingRules.FindAsync(code);
        if (rule == null)
        {
            // A new category has no rule yet
            if (!await db.ClaimCategories.AnyAsync(c => c.Code == code))
            {
                return NotFound();
            }

            rule = new RoutingRule { Code = code, DepartmentCode = request.DepartmentCode };
            db.RoutingRules.Add(rule);
        }

        if (!await db.Departments.AnyAsync(d => d.Code == request.DepartmentCode && d.IsActive))
        {
            return Problem("This department does not exist or is switched off.", statusCode: 400);
        }

        rule.DepartmentCode = request.DepartmentCode;
        await db.SaveChangesAsync();
        return Ok(rule);
    }

    public static bool IsValidFileCount(int min, int max)
    {
        return min >= 1 && max >= min;
    }
}
