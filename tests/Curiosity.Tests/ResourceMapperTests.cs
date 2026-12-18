using Curiosity.Domain;
using Curiosity.Services;

namespace Curiosity.Tests;

public class ResourceMapperTests
{
    [Fact]
    public void Keeps_http_and_https_urls_and_strips_www_from_the_domain()
    {
        var result = ResourceMapper.ToResources([
            new SuggestedResource("Britannica", "https://www.britannica.com/science/photosynthesis"),
            new SuggestedResource("Stara stranica", "http://example.org/a"),
        ]);

        Assert.Equal(["britannica.com", "example.org"], result.Select(r => r.Domain));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.org/file")]
    [InlineData("nije url")]
    [InlineData("/relativno")]
    [InlineData("")]
    public void Drops_urls_that_are_not_absolute_http_or_https(string url)
    {
        var result = ResourceMapper.ToResources([new SuggestedResource("Naslov", url)]);

        Assert.Empty(result);
    }

    [Fact]
    public void Drops_resources_without_a_title()
    {
        var result = ResourceMapper.ToResources([new SuggestedResource("  ", "https://example.org")]);

        Assert.Empty(result);
    }
}
