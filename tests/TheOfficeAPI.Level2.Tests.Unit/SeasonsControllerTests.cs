using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Common.Models;
using TheOfficeAPI.Level2.Controllers;
using TheOfficeAPI.Level2.Services;

namespace TheOfficeAPI.Level2.Tests.Unit;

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
        var response = result?.Value as ApiResponse<List<Season>>;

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
        var response = result?.Value as ApiResponse<List<Season>>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal(9, response.Data.Count); // The Office has 9 seasons
    }

    [Fact]
    public void GetSeason_WithValidSeasonNumber_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetSeason(1) as OkObjectResult;
        var response = result?.Value as ApiResponse<Season>;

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
        var response = result?.Value as ApiResponse<object>;

        // Assert - Level 2 returns 404 Not Found for invalid resources
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetSeason_WithSeasonZero_Returns404NotFound()
    {
        // Act
        var result = _controller.GetSeason(0) as NotFoundObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
    }

    [Fact]
    public void GetSeason_WithSeasonTwo_ReturnsCorrectSeason()
    {
        // Act
        var result = _controller.GetSeason(2) as OkObjectResult;
        var response = result?.Value as ApiResponse<Season>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal("2", response.Data.SeasonNumber);
        Assert.Equal(22, response.Data.EpisodeCount); // Season 2 has 22 episodes
    }

    [Fact]
    public void GetAllSeasons_ReturnsOkStatus()
    {
        // Act
        var result = _controller.GetAllSeasons() as OkObjectResult;

        // Assert - Level 2 uses proper HTTP status codes
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
    }

    [Fact]
    public void GetAllSeasons_ReturnsSeasonsInOrder()
    {
        var response = Assert.IsType<ApiResponse<List<Season>>>(
            Assert.IsType<OkObjectResult>(_controller.GetAllSeasons()).Value);

        Assert.Equal(Enumerable.Range(1, 9).Select(n => n.ToString()), response.Data!.Select(s => s.SeasonNumber));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void GetSeason_AtRangeBoundary_ReturnsRequestedSeason(int season)
    {
        var response = Assert.IsType<ApiResponse<Season>>(
            Assert.IsType<OkObjectResult>(_controller.GetSeason(season)).Value);

        Assert.Equal(season.ToString(), response.Data!.SeasonNumber);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void GetSeason_JustOutsideRange_Returns404(int season)
    {
        AssertError(_controller.GetSeason(season), 404,
            "Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).",
            "Invalid request");
    }

    [Fact]
    public void WhenServiceFails_Returns500()
    {
        // A missing service makes every service call throw
        var controller = new SeasonsController(null!);

        AssertError(controller.GetAllSeasons(), 500, null, "An error occurred while processing the request");
        AssertError(controller.GetSeason(1), 500, null, "An error occurred while processing the request");
    }

    private static void AssertError(IActionResult result, int statusCode, string? error, string message)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(statusCode, objectResult.StatusCode);
        var response = Assert.IsType<ApiResponse<object>>(objectResult.Value);
        Assert.False(response.Success);
        Assert.Null(response.Data);
        Assert.Equal(message, response.Message);
        if (error == null)
            Assert.False(string.IsNullOrEmpty(response.Error));
        else
            Assert.Equal(error, response.Error);
    }
}
