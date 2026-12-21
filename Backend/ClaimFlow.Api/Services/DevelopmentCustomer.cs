namespace ClaimFlow.Api.Services;

// Until T1's sign-in exists, every request is the same synthetic customer.
// When it does, only this class changes: it will read the ID from the signed-in user.
public class DevelopmentCustomer : ICurrentCustomer
{
    public string Id => "demo-customer-1";
}
