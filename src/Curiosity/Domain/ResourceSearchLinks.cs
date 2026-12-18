

namespace Curiosity.Domain;

/// <summary>
/// Resursi su predložene pretrage na poznatim stranicama, a ne izravni linkovi: LLM često izmisli URL-ove,
/// a bez servera ih ne možemo provjeriti (CORS). Model predlaže naslov, izvor i upit, a adresu slažemo mi.
/// </summary>
public static class ResourceSearchLinks
{
    /// <summary>Dopuštene vrijednosti za polje <c>source</c> koje model vraća.</summary>
    public static readonly IReadOnlyList<string> Sources = ["wikipedia", "britannica", "khanacademy", "youtube"];

    public static SuggestedResource? Build(string source, string query, string title)
    {
        query = query.Trim();
        title = title.Trim();
        if (query.Length == 0 || title.Length == 0) return null;

        var q = Uri.EscapeDataString(query);
        var url = source.Trim().ToLowerInvariant() switch
        {
            "wikipedia" => $"https://hr.wikipedia.org/w/index.php?search={q}",
            "britannica" => $"https://www.britannica.com/search?query={q}",
            "khanacademy" => $"https://www.khanacademy.org/search?page_search_query={q}",
            "youtube" => $"https://www.youtube.com/results?search_query={q}",
            _ => null,
        };

        return url is null ? null : new SuggestedResource(title, url);
    }
}
