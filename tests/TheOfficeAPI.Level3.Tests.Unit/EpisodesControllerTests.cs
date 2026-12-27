using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Level3.Controllers;
using TheOfficeAPI.Level3.Models;
using TheOfficeAPI.Level3.Services;

namespace TheOfficeAPI.Level3.Tests.Unit;

public class EpisodesControllerTests
{
    private readonly EpisodesController _controller;
    private readonly TheOfficeService _service;

    public EpisodesControllerTests()
    {
        _service = new TheOfficeService();
        _controller = new EpisodesController(_service);
    }

    [Fact]
    public void GetSeasonEpisodes_WithValidSeason_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(1) as OkObjectResult;
        var response = result?.Value as HateoasResponse<List<EpisodeResource>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data);
        Assert.Equal("Episodes for season 1 retrieved successfully", response.Message);
    }

    [Fact]
    public void GetSeasonEpisodes_WithInvalidSeason_Returns404NotFound()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(999) as NotFoundObjectResult;
        var response = result?.Value as HateoasResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetEpisode_WithValidParameters_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetEpisode(1, 1) as OkObjectResult;
        var response = result?.Value as HateoasResponse<EpisodeResource>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.Season);
        Assert.Equal(1, response.Data.EpisodeNumber);
        Assert.Equal("Episode retrieved successfully", response.Message);
    }

    [Fact]
    public void GetEpisode_WithInvalidSeason_Returns404NotFound()
    {
        // Act
        var result = _controller.GetEpisode(999, 1) as NotFoundObjectResult;
        var response = result?.Value as HateoasResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetEpisode_WithInvalidEpisode_Returns404NotFound()
    {
        // Act
        var result = _controller.GetEpisode(1, 999) as NotFoundObjectResult;
        var response = result?.Value as HateoasResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Episode parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetSeasonEpisodes_ReturnsAllEpisodesForSeason()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(1) as OkObjectResult;
        var response = result?.Value as HateoasResponse<List<EpisodeResource>>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal(6, response.Data.Count); // Season 1 has 6 episodes
        Assert.All(response.Data, episode =>
        {
            Assert.Equal(1, episode.Season);
        });
    }

    [Fact]
    public void GetEpisode_ReturnsCorrectEpisodeDetails()
    {
        // Act
        var result = _controller.GetEpisode(1, 1) as OkObjectResult;
        var response = result?.Value as HateoasResponse<EpisodeResource>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal(1, response.Data.Season);
        Assert.Equal(1, response.Data.EpisodeNumber);
        Assert.NotEmpty(response.Data.Title);
        Assert.NotEmpty(response.Data.ReleasedDate);
    }

    [Fact]
    public void GetSeasonEpisodes_ReturnsExactHypermediaLinks()
    {
        var response = GetSeasonEpisodesResponse(2);

        AssertLinks(response.Links,
            ("self", "/api/v3/seasons/2/episodes"),
            ("season", "/api/v3/seasons/2"),
            ("collection", "/api/v3/seasons"));
        Assert.All(response.Data!, episode => AssertLinks(episode.Links,
            ("self", $"/api/v3/seasons/2/episodes/{episode.EpisodeNumber}"),
            ("season", "/api/v3/seasons/2")));
    }

    [Fact]
    public void GetEpisode_InMiddleOfSeason_ReturnsExactHypermediaLinks()
    {
        var response = GetEpisodeResponse(2, 5);

        AssertLinks(response.Links,
            ("self", "/api/v3/seasons/2/episodes/5"),
            ("collection", "/api/v3/seasons"));
        AssertLinks(response.Data!.Links,
            ("self", "/api/v3/seasons/2/episodes/5"),
            ("next", "/api/v3/seasons/2/episodes/6"),
            ("previous", "/api/v3/seasons/2/episodes/4"),
            ("season", "/api/v3/seasons/2"),
            ("episodes", "/api/v3/seasons/2/episodes"),
            ("collection", "/api/v3/seasons"));
    }

    [Fact]
    public void GetEpisode_FirstOfSeason_HasNextButNoPreviousLink()
    {
        var response = GetEpisodeResponse(1, 1);

        AssertLinks(response.Data!.Links,
            ("self", "/api/v3/seasons/1/episodes/1"),
            ("next", "/api/v3/seasons/1/episodes/2"),
            ("season", "/api/v3/seasons/1"),
            ("episodes", "/api/v3/seasons/1/episodes"),
            ("collection", "/api/v3/seasons"));
    }

    [Fact]
    public void GetEpisode_LastOfSeason_HasPreviousButNoNextLink()
    {
        var response = GetEpisodeResponse(1, 6);

        AssertLinks(response.Data!.Links,
            ("self", "/api/v3/seasons/1/episodes/6"),
            ("previous", "/api/v3/seasons/1/episodes/5"),
            ("season", "/api/v3/seasons/1"),
            ("episodes", "/api/v3/seasons/1/episodes"),
            ("collection", "/api/v3/seasons"));
    }

    [Fact]
    public void GetEpisode_FollowingNextLinks_VisitsWholeSeasonInOrder()
    {
        var visited = new List<int?>();
        string? href = "/api/v3/seasons/1/episodes/1";

        while (href != null)
        {
            var episode = GetEpisodeResponse(1, int.Parse(href.Split('/')[^1])).Data!;
            visited.Add(episode.EpisodeNumber);
            Assert.True(visited.Count <= 6, "next links must not loop");
            href = episode.Links.SingleOrDefault(l => l.Rel == "next")?.Href;
        }

        Assert.Equal(new int?[] { 1, 2, 3, 4, 5, 6 }, visited);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void SeasonJustOutsideRange_Returns404WithCollectionLink(int season)
    {
        foreach (var result in new[] { _controller.GetSeasonEpisodes(season), _controller.GetEpisode(season, 1) })
        {
            var response = AssertError(result, 404);

            Assert.Equal("Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).", response.Error);
            Assert.Equal("Invalid request", response.Message);
            AssertLinks(response.Links, ("collection", "/api/v3/seasons"));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void GetSeasonEpisodes_SeasonAtRangeBoundary_ReturnsThatSeason(int season)
    {
        var response = GetSeasonEpisodesResponse(season);

        Assert.NotEmpty(response.Data!);
        Assert.All(response.Data!, episode => Assert.Equal(season, episode.Season));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void EpisodeJustOutsideRange_Returns404WithNavigationLinks(int episode)
    {
        var response = AssertError(_controller.GetEpisode(1, episode), 404);

        Assert.Equal("Episode parameter is outside of the scope. Please select the episode number between 1 and 6 (inclusive).", response.Error);
        Assert.Equal("Invalid request", response.Message);
        AssertLinks(response.Links,
            ("episodes", "/api/v3/seasons/1/episodes"),
            ("season", "/api/v3/seasons/1"),
            ("collection", "/api/v3/seasons"));
    }

    [Fact]
    public void WhenServiceFails_Returns500WithError()
    {
        // A missing service makes every service call throw
        var controller = new EpisodesController(null!);

        foreach (var result in new[] { controller.GetSeasonEpisodes(1), controller.GetEpisode(1, 1) })
        {
            var response = AssertError(result, 500);

            Assert.False(string.IsNullOrEmpty(response.Error));
            Assert.Equal("An error occurred while processing the request", response.Message);
        }
    }

    private HateoasResponse<List<EpisodeResource>> GetSeasonEpisodesResponse(int season)
    {
        var result = Assert.IsType<OkObjectResult>(_controller.GetSeasonEpisodes(season));
        return Assert.IsType<HateoasResponse<List<EpisodeResource>>>(result.Value);
    }

    private HateoasResponse<EpisodeResource> GetEpisodeResponse(int season, int episode)
    {
        var result = Assert.IsType<OkObjectResult>(_controller.GetEpisode(season, episode));
        return Assert.IsType<HateoasResponse<EpisodeResource>>(result.Value);
    }

    private static HateoasResponse<object> AssertError(IActionResult result, int statusCode)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(statusCode, objectResult.StatusCode);
        var response = Assert.IsType<HateoasResponse<object>>(objectResult.Value);
        Assert.False(response.Success);
        Assert.Null(response.Data);
        return response;
    }

    private static void AssertLinks(IEnumerable<Link> links, params (string Rel, string Href)[] expected)
    {
        Assert.Equal(
            expected.Select(e => (e.Rel, e.Href, Method: "GET")),
            links.Select(l => (l.Rel, l.Href, l.Method)));
    }
}
