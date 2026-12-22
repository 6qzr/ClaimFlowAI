using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// The vehicles a session may see, and how the customer is linked to each one (BR-ID-06).
//   Option A: vehicles they own, vehicles on policies they hold, and vehicles they are named to drive.
//   Option B: only the vehicle on the one policy they signed in with.
public class VehicleService(IIdentityRepository identity, IPolicyRepository policies)
{
    public async Task<List<VehicleResponse>> ListAsync(VerifiedSession session)
    {
        var result = new List<VehicleResponse>();

        if (session.Role == "customer-full")
        {
            var customerId = session.CustomerId!.Value;

            foreach (var vehicle in await identity.ListVehiclesOwnedByAsync(customerId))
            {
                Add(result, vehicle, "owner");
            }
            foreach (var policy in await policies.ListHeldByCustomerAsync(customerId))
            {
                Add(result, await VehicleOnLatestVersionAsync(policy), "policyholder");
            }
            foreach (var policy in await policies.ListDrivenByCustomerAsync(customerId))
            {
                Add(result, await VehicleOnLatestVersionAsync(policy), "authorised driver");
            }
        }
        else
        {
            var policy = await policies.FindAsync(session.PolicyId!.Value);
            if (policy != null)
            {
                Add(result, await VehicleOnLatestVersionAsync(policy), "insured");
            }
        }

        return result;
    }

    private async Task<Vehicle> VehicleOnLatestVersionAsync(Policy policy)
    {
        var latest = await policies.FindLatestVersionAsync(policy.Id);
        return await policies.FindVehicleAsync(latest.VehicleId);
    }

    // Each vehicle appears once, with its first (strongest) link: owner, then policyholder, then driver.
    private static void Add(List<VehicleResponse> list, Vehicle v, string relationship)
    {
        if (list.All(x => x.Id != v.Id))
        {
            list.Add(new VehicleResponse(v.Id, v.PlateNumber, v.Make, v.Model, v.Year, relationship));
        }
    }
}