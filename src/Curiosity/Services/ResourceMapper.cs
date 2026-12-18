using Curiosity.Domain;

namespace Curiosity.Services;

/// <summary>
/// Pretvara prijedloge resursa iz LLM-a u spremljene resurse. Prihvaća samo apsolutne
/// http(s) adrese. Provjera da adresa stvarno postoji ne može u pregledniku (CORS),
/// pa ide u Edge Function; ovdje je samo sintaktička provjera.
/// </summary>
public static class ResourceMapper
{
    public static IReadOnlyList<Resource> ToResources(IEnumerable<SuggestedResource> suggested)
    {
        var result = new List<Resource>();
        foreach (var s in suggested)
        {
            if (!Uri.TryCreate(s.Url, UriKind.Absolute, out var uri)) continue;
            if (uri.Scheme is not ("http" or "https")) continue;
            if (string.IsNullOrWhiteSpace(s.Title)) continue;

            var domain = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            result.Add(new Resource(Guid.NewGuid(), s.Title.Trim(), uri.AbsoluteUri, domain));
        }
        return result;
    }
}
