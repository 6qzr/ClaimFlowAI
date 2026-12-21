namespace ClaimFlow.Api.Services;

// The answer from a government registry.
//   Available = false -> the registry is down (BR-ID-05: verification "pending", continue).
//   Name = null       -> the registry has no record of that number.
public record RegistryAnswer(bool Available, string? Name);

// The licence and vehicle registries (fake government APIs).
// A real client would call the government over HTTP; only this interface's class would change.
public interface IRegistryClient
{
    // Who holds this driving licence.
    Task<RegistryAnswer> LookupLicenceAsync(string licenceNumber);

    // Who this vehicle is registered to.
    Task<RegistryAnswer> LookupVehicleAsync(string plateNumber);
}

// Mock registries with fixed answers, so every BR-ID-05 case can be shown in a demo:
//   LIC-1004 (Khalid)  -> the licence registry is "down"      -> verification pending
//   LIC-1005 (Maryam)  -> the registry spells her name "Mariam" -> registry discrepancy
public class MockRegistryClient : IRegistryClient
{
    private static readonly Dictionary<string, string> LicenceHolders = new()
    {
        ["LIC-1001"] = "Ahmed Al Balushi",
        ["LIC-1002"] = "Salim Al Hinai",
        ["LIC-1003"] = "Fatma Al Rawahi",
        ["LIC-1005"] = "Mariam Al Lawati",
    };

    private const string LicenceRegistryDownFor = "LIC-1004";

    private static readonly Dictionary<string, string> VehicleOwners = new()
    {
        ["1001 A"] = "Ahmed Al Balushi",
        ["1002 A"] = "Ahmed Al Balushi",
        ["2001 B"] = "Salim Al Hinai",
        ["3001 C"] = "Oman Logistics LLC",
        ["4001 D"] = "Maryam Al Lawati",
    };

    public Task<RegistryAnswer> LookupLicenceAsync(string licenceNumber)
    {
        if (licenceNumber == LicenceRegistryDownFor)
        {
            return Task.FromResult(new RegistryAnswer(false, null));
        }

        return Task.FromResult(new RegistryAnswer(true, LicenceHolders.GetValueOrDefault(licenceNumber)));
    }

    public Task<RegistryAnswer> LookupVehicleAsync(string plateNumber) =>
        Task.FromResult(new RegistryAnswer(true, VehicleOwners.GetValueOrDefault(plateNumber)));
}