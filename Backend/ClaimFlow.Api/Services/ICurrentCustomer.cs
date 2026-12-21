namespace ClaimFlow.Api.Services;

// Who is calling. The API asks this, never the request body, so a customer can't
// pretend to be someone else by changing a JSON field.
public interface ICurrentCustomer
{
    string Id { get; }
}
