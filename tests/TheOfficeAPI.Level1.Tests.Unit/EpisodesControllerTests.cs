using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Common.Models;
using TheOfficeAPI.Level1.Controllers;
using TheOfficeAPI.Level1.Services;

namespace TheOfficeAPI.Level1.Tests.Unit;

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
        var response = result?.Value as ApiResponse<List<Episode>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("Episodes for season 1 retrieved successfully", response.Message);
    }

    [Fact]
    public void GetSeasonEpisodes_WithInvalidSeason_ReturnsErrorResponse()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(999) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode); // Level 1 still returns 200 OK
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetSeasonEpisodes_WithSeasonZero_ReturnsErrorResponse()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(0) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
    }

    [Fact]
    public void GetEpisode_WithValidParameters_ReturnsSuccessResponse()
    {
        // Act
        var result = _controller.GetEpisode(1, 1) as OkObjectResult;
        var response = result?.Value as ApiResponse<Episode>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("Episode retrieved successfully", response.Message);
    }

    [Fact]
    public void GetEpisode_WithInvalidSeason_ReturnsErrorResponse()
    {
        // Act
        var result = _controller.GetEpisode(999, 1) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetEpisode_WithInvalidEpisode_ReturnsErrorResponse()
    {
        // Act
        var result = _controller.GetEpisode(1, 999) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Episode parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void GetEpisode_WithValidSeasonAndEpisode_ReturnsCorrectEpisode()
    {
        // Act
        var result = _controller.GetEpisode(2, 1) as OkObjectResult;
        var response = result?.Value as ApiResponse<Episode>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal(2, response.Data.Season);
        Assert.Equal(1, response.Data.EpisodeNumber);
    }

    [Fact]
    public void GetSeasonEpisodes_ReturnsCorrectNumberOfEpisodes()
    {
        // Act
        var result = _controller.GetSeasonEpisodes(1) as OkObjectResult;
        var response = result?.Value as ApiResponse<List<Episode>>;

        // Assert
        Assert.NotNull(response?.Data);
        Assert.Equal(6, response.Data.Count); // Season 1 has 6 episodes
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void SeasonJustOutsideRange_ReturnsError(int season)
    {
        // Level 1 reports errors in the body and still returns 200 OK
        const string error = "Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).";

        AssertError(_controller.GetSeasonEpisodes(season), 200, error, "Invalid request");
        AssertError(_controller.GetEpisode(season, 1), 200, error, "Invalid request");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void EpisodeJustOutsideRange_ReturnsError(int episode)
    {
        AssertError(_controller.GetEpisode(1, episode), 200,
            "Episode parameter is outside of the scope. Please select the episode number between 1 and 6 (inclusive).",
            "Invalid request");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 6)]
    [InlineData(9, 1)]
    [InlineData(9, 23)]
    public void RangeBoundaries_ReturnRequestedData(int season, int episode)
    {
        var episodes = Assert.IsType<ApiResponse<List<Episode>>>(
            Assert.IsType<OkObjectResult>(_controller.GetSeasonEpisodes(season)).Value);
        Assert.All(episodes.Data!, e => Assert.Equal(season, e.Season));

        var response = Assert.IsType<ApiResponse<Episode>>(
            Assert.IsType<OkObjectResult>(_controller.GetEpisode(season, episode)).Value);
        Assert.Equal(season, response.Data!.Season);
        Assert.Equal(episode, response.Data.EpisodeNumber);
    }

    [Fact]
    public void WhenServiceFails_ReturnsError()
    {
        // A missing service makes every service call throw
        var controller = new EpisodesController(null!);

        AssertError(controller.GetSeasonEpisodes(1), 200, null, "An error occurred while processing the request");
        AssertError(controller.GetEpisode(1, 1), 200, null, "An error occurred while processing the request");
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
