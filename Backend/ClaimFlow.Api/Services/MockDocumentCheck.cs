using ClaimFlow.Api.Enums;

namespace ClaimFlow.Api.Services;

// Stands in for the AI document check until Sprint 2 (LiteLLM). The result comes from the
// file name only, so a demo always gives the same answer: "blurry" needs replacement,
// "unclear" waits for a person, anything else is accepted (BR-DOC-03).
public static class MockDocumentCheck
{
    public static (DocumentStatus Status, string Reason) Check(string fileName)
    {
        var name = fileName.ToLowerInvariant();
        if (name.Contains("blurry"))
        {
            return (DocumentStatus.NeedsReplacement, "The image is blurry; upload a clearer one");
        }

        if (name.Contains("unclear"))
        {
            return (DocumentStatus.ManualVerificationPending, "The check was not sure; a person will look at it");
        }

        return (DocumentStatus.AcceptedForIntake, "Readable and the right kind of document");
    }
}
