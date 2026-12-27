using Microsoft.AspNetCore.Mvc;
using TheOfficeAPI.Common.Models;
using TheOfficeAPI.Level1.Controllers;
using TheOfficeAPI.Level1.Services;

namespace TheOfficeAPI.Level1.Tests.Unit;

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
    public void GetAllSeasons_AlwaysReturnsOkStatus()
    {
        // Act
        var result = _controller.GetAllSeasons() as OkObjectResult;

        // Assert - Level 1 still returns 200 OK for all responses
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

    [Fact]
    public void WhenServiceFails_ReturnsError()
    {
        // A missing service makes every service call throw
        var controller = new SeasonsController(null!);

        AssertError(controller.GetAllSeasons(), 200, null, "An error occurred while processing the request");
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
