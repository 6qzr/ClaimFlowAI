using ClaimFlow.Api.Models;
using ClaimFlow.Api.Repositories;

namespace ClaimFlow.Api.Services;

// The outcome of the checks: "verified", "flagged" or "pending", and the reasons.
public record CheckResult(string Status, List<string> Flags);

// BR-ID-05: compares our records with the registries when a session starts.
// Problems are flagged for staff, and the customer always continues.
//   expired licence / expired registration / registry discrepancy -> "flagged"
//   a registry is down                                            -> "pending"
public class IdentityChecks(IIdentityRepository identity, IRegistryClient registry)
{
    public async Task<CheckResult> CheckAsync(OtpChallenge challenge, DateTimeOffset now)
    {
        // "Today" in Oman, not in UTC (like BR-INC-02). Oman is UTC+4 all year, with no daylight saving.
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(4)).DateTime);
        var flags = new List<string>();
        var registryDown = false;
        List<Vehicle> vehicles;

        if (challenge.CustomerId is Guid customerId)
        {
            // Option A: a person is identified, so check their licence and the vehicles they own.
            var customer = (await identity.FindCustomerByIdAsync(customerId))!;
            if (customer.LicenceExpiry < today)
            {
                flags.Add("expired licence");
            }

            var licence = await registry.LookupLicenceAsync(customer.LicenceNumber);
            if (!licence.Available)
            {
                registryDown = true;
            }
            else if (licence.Name != customer.FullName)
            {
                flags.Add("registry discrepancy");
            }

            vehicles = await identity.ListVehiclesOwnedByAsync(customerId);
        }
        else
        {
            // Option B: no person is identified, so only the policy's vehicles are checked.
            vehicles = await identity.ListVehiclesOnPolicyAsync(challenge.PolicyId!.Value);
        }

        if (vehicles.Any(v => v.RegistrationExpiry < today))
        {
            flags.Add("expired registration");
        }

        foreach (var vehicle in vehicles)
        {
            var answer = await registry.LookupVehicleAsync(vehicle.PlateNumber);
            if (!answer.Available)
            {
                registryDown = true;
            }
            else if (answer.Name != await identity.FindVehicleOwnerNameAsync(vehicle.Id))
            {
                flags.Add("registry discrepancy");
            }
        }

        if (registryDown)
        {
            flags.Add("registry unavailable");
        }

        var status = registryDown ? "pending" : flags.Count > 0 ? "flagged" : "verified";
        return new CheckResult(status, flags.Distinct().ToList());
    }
}