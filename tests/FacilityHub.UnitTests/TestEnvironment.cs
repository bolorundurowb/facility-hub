using System.Runtime.CompilerServices;

namespace FacilityHub.UnitTests;

internal static class TestEnvironment
{
    public const string FrontendUrl = "https://app.facilityhub.test";

    public const string ServiceEmail = "no-reply@facilityhub.test";

    // EmailTemplateHelpers reads FRONTEND_URL once, in a static field, so the variables must exist
    // before any test touches that type.
    [ModuleInitializer]
    internal static void SetVariables()
    {
        Environment.SetEnvironmentVariable("FRONTEND_URL", FrontendUrl);
        Environment.SetEnvironmentVariable("SERVICE_EMAIL", ServiceEmail);
        Environment.SetEnvironmentVariable("MAILGUN_DOMAIN", "mailgun.invalid");
        Environment.SetEnvironmentVariable("MAILGUN_API_KEY", "not-a-real-key");
        Environment.SetEnvironmentVariable("CLOUDINARY_URL", "cloudinary://test:test@test");
    }
}
