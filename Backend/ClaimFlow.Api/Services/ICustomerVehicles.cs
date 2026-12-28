namespace ClaimFlow.Api.Services;

// The cars and policies the signed-in customer may see, by T1's scope rules (BR-ID-01, BR-ID-02,
// BR-ID-06, BR-ID-07). Kept apart from ICurrentCustomer so other teams' code that only needs
// "who is calling" doesn't have to know about cars.
public interface ICustomerVehicles
{
    Task<List<Guid>> ListVehicleIdsAsync();

    Task<List<Guid>> ListPolicyIdsAsync();
}
