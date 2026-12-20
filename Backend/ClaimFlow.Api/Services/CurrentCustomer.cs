namespace ClaimFlow.Api.Services;

// Who is calling. The API asks this, never the request body, so a customer can't
// pretend to be someone else by changing a JSON field.
public interface ICurrentCustomer
{
    string Id { get; }
}

// Until T1's sign-in exists, every request is the same synthetic customer.
// When it does, only this class changes: it will read the ID from the signed-in user.
public class DevelopmentCustomer : ICurrentCustomer
{
    public string Id => "demo-customer-1";
}
