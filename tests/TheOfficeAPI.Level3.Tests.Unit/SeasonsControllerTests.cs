using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Level3.Controllers;
using TheOfficeAPI.Level3.Models;
using TheOfficeAPI.Level3.Services;

namespace TheOfficeAPI.Level3.Tests.Unit;

public class SeasonsControllerTests
{
    private readonly SeasonsController _controller;
    private readonly TheOfficeService _service;

    public SeasonsControllerTests()
    {
        _service = new TheOfficeService();
        _controller = new SeasonsController(_service);
    }

    [Fact]
    public void GetAllSeasons_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetAllSeasons() as OkObjectResult;
        var response = result?.Value as HateoasResponse<List<SeasonResource>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data);
        Assert.Equal("Seasons retrieved successfully", response.Message);
    }

    [Fact]
    public void GetAllSeasons_ReturnsAllSeasons()
    {
        // Act
        var result = _controller.GetAllSeasons() as OkObjectResult;
        var response = result?.Value as HateoasResponse<List<SeasonResource>>;

        // Assert
        Assert.NotNull(response?.Data);
        // The Office has 9 seasons, listed in order
        Assert.Equal(Enumerable.Range(1, 9).Select(n => n.ToString()), response.Data.Select(s => s.SeasonNumber));
    }

    [Fact]
    public void GetSeason_WithValidSeasonNumber_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetSeason(1) as OkObjectResult;
        var response = result?.Value as HateoasResponse<SeasonResource>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("1", response.Data.SeasonNumber);
        Assert.Equal("Season 1 retrieved successfully", response.Message);
    }

    [Fact]
    public void GetSeason_WithInvalidSeasonNumber_Returns404NotFound()
    {
        // Act
        var result = _controller.GetSeason(999) as NotFoundObjectResult;
        var response = result?.Value as HateoasResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);

        // Even error responses should include helpful links
        Assert.NotNull(response.Links);
        var collectionLink = response.Links.FirstOrDefault(l => l.Rel == "collection");
        Assert.NotNull(collectionLink);
    }

    [Fact]
    public void GetSeason_WithSeasonTwo_ReturnsCorrectSeason()
    {
        // Act
        var result = _controller.GetSeason(2) as OkObjectResult;
        var response = result?.Value as HateoasResponse<SeasonResource>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal("2", response.Data.SeasonNumber);
        Assert.True(response.Data.EpisodeCount > 0);
    }

    [Fact]
    public void GetAllSeasons_ReturnsExactHypermediaLinks()
    {
        var result = Assert.IsType<OkObjectResult>(_controller.GetAllSeasons());
        var response = Assert.IsType<HateoasResponse<List<SeasonResource>>>(result.Value);

        AssertLinks(response.Links, ("self", "/api/v3/seasons"));
        Assert.All(response.Data!, season => AssertLinks(season.Links,
            ("self", $"/api/v3/seasons/{season.SeasonNumber}"),
            ("episodes", $"/api/v3/seasons/{season.SeasonNumber}/episodes")));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(9)]
    public void GetSeason_ReturnsRequestedSeasonWithExactHypermediaLinks(int season)
    {
        var result = Assert.IsType<OkObjectResult>(_controller.GetSeason(season));
        var response = Assert.IsType<HateoasResponse<SeasonResource>>(result.Value);

        Assert.Equal(season.ToString(), response.Data!.SeasonNumber);
        AssertLinks(response.Links,
            ("self", $"/api/v3/seasons/{season}"),
            ("collection", "/api/v3/seasons"));
        AssertLinks(response.Data.Links,
            ("self", $"/api/v3/seasons/{season}"),
            ("episodes", $"/api/v3/seasons/{season}/episodes"),
            ("collection", "/api/v3/seasons"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void GetSeason_JustOutsideRange_Returns404WithCollectionLink(int season)
    {
        var response = AssertError(_controller.GetSeason(season), 404);

        Assert.Equal("Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).", response.Error);
        Assert.Equal("Invalid request", response.Message);
        AssertLinks(response.Links, ("collection", "/api/v3/seasons"));
    }

    [Fact]
    public void WhenServiceFails_Returns500WithError()
    {
        // A missing service makes every service call throw
        var controller = new SeasonsController(null!);

        foreach (var result in new[] { controller.GetAllSeasons(), controller.GetSeason(1) })
        {
            var response = AssertError(result, 500);

            Assert.False(string.IsNullOrEmpty(response.Error));
            Assert.Equal("An error occurred while processing the request", response.Message);
        }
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
