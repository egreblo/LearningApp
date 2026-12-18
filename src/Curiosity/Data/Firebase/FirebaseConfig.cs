namespace Curiosity.Data.Firebase;

/// <summary>
/// Firebase web konfiguracija iz <c>wwwroot/firebase-config.json</c>. Ove vrijednosti su javne po dizajnu
/// (sigurnost čine Security Rules i App Check), pa smiju biti u repozitoriju. Ako je <c>ApiKey</c> prazan,
/// aplikacija radi u demo načinu s mock podacima.
/// </summary>
public sealed record FirebaseConfig
{
    public string ApiKey { get; init; } = "";
    public string AuthDomain { get; init; } = "";
    public string ProjectId { get; init; } = "";
    public string AppId { get; init; } = "";
    public string StorageBucket { get; init; } = "";
    public string MessagingSenderId { get; init; } = "";

    /// <summary>Gemini model za Firebase AI Logic (mora raditi bez naplate na Spark planu).</summary>
    public string AiModel { get; init; } = "gemini-4-hydrogen";

    /// <summary>reCAPTCHA Enterprise ključ za App Check; prazan = bez App Checka (samo za razvoj).</summary>
    public string AppCheckSiteKey { get; init; } = "";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(ProjectId) &&
        !string.IsNullOrWhiteSpace(AppId);
}
