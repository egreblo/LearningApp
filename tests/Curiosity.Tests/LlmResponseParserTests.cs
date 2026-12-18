using Curiosity.Data.Firebase;
using Curiosity.Domain;

namespace Curiosity.Tests;

public class LlmResponseParserTests
{
    private const string Valid = """
        {
          "topic": "Biologija",
          "title": "Kako radi fotosinteza?",
          "short_answer": "Biljke pretvaraju svjetlost u energiju.",
          "resources": [
            { "title": "Fotosinteza", "source": "wikipedia", "query": "Fotosinteza" },
            { "title": "Video", "source": "youtube", "query": "fotosinteza objašnjenje" }
          ]
        }
        """;

    [Fact]
    public void Parses_a_valid_response_and_builds_search_links()
    {
        var result = LlmResponseParser.ParseNewQuestion(Valid);

        Assert.Equal("Biologija", result.Topic);
        Assert.Equal("Kako radi fotosinteza?", result.Title);
        Assert.Equal("Biljke pretvaraju svjetlost u energiju.", result.ShortAnswer);
        Assert.Equal(2, result.Resources.Count);
        Assert.Equal("https://hr.wikipedia.org/w/index.php?search=Fotosinteza", result.Resources[0].Url);
        Assert.StartsWith("https://www.youtube.com/results?search_query=fotosinteza%20obja", result.Resources[1].Url);
    }

    [Theory]
    [InlineData("""{ "title": "t", "short_answer": "a", "resources": [] }""", "topic")]
    [InlineData("""{ "topic": "x", "short_answer": "a" }""", "title")]
    [InlineData("""{ "topic": "x", "title": "t", "short_answer": "   " }""", "short_answer")]
    public void Rejects_a_response_with_a_missing_required_field(string json, string field)
    {
        var ex = Assert.Throws<LlmFormatException>(() => LlmResponseParser.ParseNewQuestion(json));

        Assert.Contains(field, ex.Message);
    }

    [Theory]
    [InlineData("nije json")]
    [InlineData("[1,2,3]")]
    [InlineData("")]
    public void Rejects_output_that_is_not_a_json_object(string json) =>
        Assert.Throws<LlmFormatException>(() => LlmResponseParser.ParseNewQuestion(json));

    [Fact]
    public void Drops_resources_with_an_unknown_source_or_empty_query_and_keeps_at_most_three()
    {
        var json = """
            {
              "topic": "T", "title": "t", "short_answer": "a",
              "resources": [
                { "title": "Loš izvor", "source": "evil.example", "query": "x" },
                { "title": "Prazan upit", "source": "wikipedia", "query": " " },
                { "title": "1", "source": "wikipedia", "query": "a" },
                { "title": "2", "source": "wikipedia", "query": "b" },
                { "title": "3", "source": "wikipedia", "query": "c" },
                { "title": "4", "source": "wikipedia", "query": "d" }
              ]
            }
            """;

        var result = LlmResponseParser.ParseNewQuestion(json);

        // Prva tri unosa se razmatraju: dva odbačena, jedan valjan.
        Assert.Equal(["1"], result.Resources.Select(r => r.Title));
    }

    [Fact]
    public void A_response_without_resources_is_valid()
    {
        var result = LlmResponseParser.ParseNewQuestion("""{ "topic": "T", "title": "t", "short_answer": "a" }""");

        Assert.Empty(result.Resources);
    }
}

public class ResourceSearchLinksTests
{
    [Theory]
    [InlineData("wikipedia", "https://hr.wikipedia.org/w/index.php?search=crne%20rupe")]
    [InlineData("britannica", "https://www.britannica.com/search?query=crne%20rupe")]
    [InlineData("khanacademy", "https://www.khanacademy.org/search?page_search_query=crne%20rupe")]
    [InlineData("YouTube", "https://www.youtube.com/results?search_query=crne%20rupe")]
    public void Builds_a_search_url_for_each_known_source(string source, string expected) =>
        Assert.Equal(expected, ResourceSearchLinks.Build(source, "crne rupe", "Naslov")?.Url);

    [Fact]
    public void Escapes_characters_that_could_break_out_of_the_query()
    {
        var link = ResourceSearchLinks.Build("wikipedia", "a&b=c#d", "Naslov");

        Assert.Equal("https://hr.wikipedia.org/w/index.php?search=a%26b%3Dc%23d", link?.Url);
    }

    [Theory]
    [InlineData("google", "x", "t")]
    [InlineData("wikipedia", "", "t")]
    [InlineData("wikipedia", "x", " ")]
    public void Returns_null_for_unknown_source_or_empty_fields(string source, string query, string title) =>
        Assert.Null(ResourceSearchLinks.Build(source, query, title));
}
