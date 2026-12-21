namespace ClaimFlow.Api.Services;

// Sends the 6-digit code to the customer's phone.
public interface IOtpSender
{
    void Send(string mobile, string code);
}

// There is no real SMS in this project. In development the code is written to the API log,
// so you can copy it from the terminal. A real SMS sender would only replace this class.
public class DevelopmentOtpSender(ILogger<DevelopmentOtpSender> logger) : IOtpSender
{
    public void Send(string mobile, string code)
    {
        // Only the last 4 digits of the mobile go in the log.
        logger.LogInformation("Development SMS to ****{Last4}: your Aman code is {Code}", mobile[^4..], code);
    }
}

// Used outside Development: there is no SMS provider yet, and the code must never reach a log.
public class NoSmsOtpSender(ILogger<NoSmsOtpSender> logger) : IOtpSender
{
    public void Send(string mobile, string code)
    {
        logger.LogWarning("No SMS provider is configured, so the code for ****{Last4} was not sent", mobile[^4..]);
    }
}
