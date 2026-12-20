using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Tests;

public class EventsControllerTests
{
    [Fact]
    public void Accepts_an_event_with_a_type()
    {
        var result = new EventsController().Receive(new EventRequest("claim.submitted", Guid.NewGuid()));

        Assert.IsType<AcceptedResult>(result);
    }

    [Fact]
    public void Rejects_an_event_without_a_type()
    {
        var result = new EventsController().Receive(new EventRequest("", Guid.NewGuid()));

        Assert.Equal(400, ((ObjectResult)result).StatusCode);
    }
}
