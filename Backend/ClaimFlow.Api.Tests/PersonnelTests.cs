using ClaimFlow.Api.Controllers;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Tests;

public class PersonnelTests
{
    [Fact]
    public void QueueIsNotReady()
    {
        PersonnelService service = new PersonnelService();

        bool result = service.IsQueueReady();

        Assert.False(result);
    }
    [Fact]
    public void GetQueueReturns501()
    {
        PersonnelService service = new PersonnelService();

        PersonnelController controller = new PersonnelController(service);

        var result = controller.GetQueue();
        
        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(501, response.StatusCode);
    }
    [Fact]
    public void LoginReturns501()
    {
        PersonnelService service = new PersonnelService();

        PersonnelController controller = new PersonnelController(service);

        var result = controller.Login();
        
        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(501, response.StatusCode);
    }
}

