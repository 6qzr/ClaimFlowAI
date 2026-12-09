using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimFlow.SharedKernel.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ClaimFlow.Api.Tests;

/// <summary>T2 task 1.2 (#15): the draft endpoints answer with the fixed sample draft.</summary>
public sealed class IncidentsEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Sample = "/api/incidents/drafts/6f1c2b9e-0000-4000-8000-0000000000c1";
    private readonly HttpClient _client = factory.CreateClientAs(Roles.CustomerFull);

    [Fact]
    public async Task Starting_a_draft_points_to_it()
    {
        var response = await _client.PostAsJsonAsync("/api/incidents/drafts",
            new { vehicleId = Guid.NewGuid(), policyId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Sample, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task The_summary_shows_every_fact_with_its_provenance()
    {
        var summary = await _client.GetFromJsonAsync<JsonElement>(Sample);

        Assert.Equal("Draft", summary.GetProperty("status").GetString());
        var unknown = summary.GetProperty("facts").EnumerateArray().Single(f => f.GetProperty("name").GetString() == "other_parties");
        Assert.Equal("unknown", unknown.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, unknown.GetProperty("value").ValueKind);
    }

    [Fact]
    public async Task Another_draft_answers_as_if_it_did_not_exist()
    {
        var response = await _client.GetAsync($"/api/incidents/drafts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("not_found", await Code(response));
    }

    [Fact]
    public async Task A_message_gets_the_extracted_facts_and_a_follow_up_question()
    {
        var response = await _client.PostAsJsonAsync($"{Sample}/messages",
            new { text = "Yesterday evening a car hit mine while it was parked at City Centre Muscat" });
        var turn = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("ok", turn.GetProperty("aiStatus").GetString());
        Assert.Contains("other_parties", turn.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public async Task A_correction_is_confirmed_with_source_customer()
    {
        var response = await _client.PutAsJsonAsync($"{Sample}/facts/location", new { value = "الخوير" });
        var fact = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("الخوير", fact.GetProperty("value").GetString());
        Assert.Equal("confirmed", fact.GetProperty("state").GetString());
        Assert.Equal("customer", fact.GetProperty("source").GetString());
    }

    [Fact]
    public async Task A_category_that_is_not_configured_is_refused()
    {
        var response = await _client.PutAsJsonAsync($"{Sample}/components", new { categories = new[] { "windscreen", "engine_failure" } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("invalid_category", await Code(response));
    }

    [Fact]
    public async Task Each_category_is_kept_once()
    {
        var response = await _client.PutAsJsonAsync($"{Sample}/components",
            new { categories = new[] { "windscreen", "own_vehicle_damage", "windscreen" } });
        var summary = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(["windscreen", "own_vehicle_damage"],
            summary.GetProperty("components").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public async Task An_incomplete_draft_cannot_leave_draft()
    {
        var response = await _client.PostAsync($"{Sample}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("incident_incomplete", await Code(response));
    }

    [Theory]
    [InlineData("Location")]
    [InlineData("incident-date")]
    public async Task Fact_names_are_snake_case(string name)
    {
        var response = await _client.PutAsJsonAsync($"{Sample}/facts/{name}", new { value = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<string?> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
}
