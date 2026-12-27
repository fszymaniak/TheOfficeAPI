using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Common.Models;
using TheOfficeAPI.Level0.Controllers;
using TheOfficeAPI.Level0.Services;

namespace TheOfficeAPI.Level0.Tests.Unit;

public class Level0ControllerTests
{
    private readonly Level0Controller _controller;
    private readonly TheOfficeService _service;

    public Level0ControllerTests()
    {
        _service = new TheOfficeService();
        _controller = new Level0Controller(_service);
    }

    [Fact]
    public void HandleRequest_GetAllSeasons_ReturnsSuccessResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getAllSeasons" };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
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
    public void HandleRequest_GetSeasonEpisodes_WithValidSeason_ReturnsSuccessResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getSeasonEpisodes", Season = 1 };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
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
    public void HandleRequest_GetSeasonEpisodes_WithNullSeason_ReturnsErrorResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getSeasonEpisodes", Season = null };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Equal("Season parameter is required", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void HandleRequest_GetSeasonEpisodes_WithInvalidSeason_ReturnsErrorResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getSeasonEpisodes", Season = 999 };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<List<Episode>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void HandleRequest_GetEpisode_WithValidParameters_ReturnsSuccessResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getEpisode", Season = 1, Episode = 1 };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<Episode>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("Episode retrieved successfully", response.Message);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(1, null)]
    [InlineData(null, null)]
    public void HandleRequest_GetEpisode_WithNullParameters_ReturnsErrorResponse(int? season, int? episode)
    {
        // Arrange
        var request = new ApiRequest { Action = "getEpisode", Season = season, Episode = episode };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Equal("Both season and episode parameters are required", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void HandleRequest_GetEpisode_WithInvalidSeason_ReturnsErrorResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getEpisode", Season = 999, Episode = 1 };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<List<Episode>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Season parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void HandleRequest_GetEpisode_WithInvalidEpisode_ReturnsErrorResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "getEpisode", Season = 1, Episode = 999 };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<List<Episode>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Contains("Episode parameter is outside of the scope", response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Fact]
    public void HandleRequest_UnknownAction_ReturnsErrorResponse()
    {
        // Arrange
        var request = new ApiRequest { Action = "unknownAction" };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<object>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.False(response.Success);
        Assert.Equal("Unknown action: unknownAction", response.Error);
        Assert.Equal("Invalid action", response.Message);
    }

    [Fact]
    public void HandleRequest_CaseInsensitiveActions_WorksCorrectly()
    {
        // Arrange
        var request = new ApiRequest { Action = "GETALLSEASONS" };

        // Act
        var result = _controller.HandleRequest(request) as OkObjectResult;
        var response = result?.Value as ApiResponse<List<Season>>;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
    }

    [Theory]
    [InlineData(0, 1, "Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).")]
    [InlineData(10, 1, "Season parameter is outside of the scope. Please select the season number between 1 and 9 (inclusive).")]
    [InlineData(1, 0, "Episode parameter is outside of the scope. Please select the episode number between 1 and 6 (inclusive).")]
    [InlineData(1, 7, "Episode parameter is outside of the scope. Please select the episode number between 1 and 6 (inclusive).")]
    public void HandleRequest_GetEpisode_JustOutsideRange_ReturnsError(int season, int episode, string error)
    {
        var request = new ApiRequest { Action = "getEpisode", Season = season, Episode = episode };

        var result = Assert.IsType<OkObjectResult>(_controller.HandleRequest(request));
        var response = Assert.IsType<ApiResponse<List<Episode>>>(result.Value);

        Assert.False(response.Success);
        Assert.Equal(error, response.Error);
        Assert.Equal("Invalid request", response.Message);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 6)]
    [InlineData(9, 1)]
    [InlineData(9, 23)]
    public void HandleRequest_GetEpisode_AtRangeBoundary_ReturnsRequestedEpisode(int season, int episode)
    {
        var request = new ApiRequest { Action = "getEpisode", Season = season, Episode = episode };

        var result = Assert.IsType<OkObjectResult>(_controller.HandleRequest(request));
        var response = Assert.IsType<ApiResponse<Episode>>(result.Value);

        Assert.True(response.Success);
        Assert.Equal(season, response.Data!.Season);
        Assert.Equal(episode, response.Data.EpisodeNumber);
    }

    [Fact]
    public void HandleRequest_WhenServiceFails_ReturnsErrorInBody()
    {
        // A missing service makes every service call throw
        var controller = new Level0Controller(null!);

        var result = Assert.IsType<OkObjectResult>(controller.HandleRequest(new ApiRequest { Action = "getAllSeasons" }));
        var response = Assert.IsType<ApiResponse<object>>(result.Value);

        Assert.False(response.Success);
        Assert.False(string.IsNullOrEmpty(response.Error));
        Assert.Equal("An error occurred while processing the request", response.Message);
    }
}
