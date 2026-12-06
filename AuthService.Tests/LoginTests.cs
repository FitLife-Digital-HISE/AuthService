using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using Moq;
using AuthService.Controllers;
using System.Net;
using System.Net.Http.Json;
using AuthService.Models;



namespace AuthServiceTests;

[TestClass]
public class LoginTests
{
    private Mock<ILogger<AuthController>> _mockLogger;
    private Mock<IConfiguration> _mockConfig;
    private AuthController _controller;

    private string username = "testuser";
    private string password = "Password123";

    [TestInitialize]
    public void Setup()
    {
        _mockLogger = new Mock<ILogger<AuthController>>();
        _mockConfig = new Mock<IConfiguration>();

        _mockConfig.Setup(c => c["UserService:BaseUrl"])
            .Returns("http://localhost:5003");

        _mockConfig.Setup(c => c["Secret"])
            .Returns("ThisIsASecretKeyWithAtLeast32Characters");

        _mockConfig.Setup(c => c["Issuer"])
            .Returns("AuthService");

    }

    [TestMethod]
    public async Task Login_ReturnsUnauthorized_WhenUserIsNotFound()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(HttpStatusCode.NotFound);
        var httpClient = new HttpClient(handler);

        _controller = new AuthController(
            _mockLogger.Object,
            _mockConfig.Object,
            httpClient
        );

        var login = new LoginModel
        {
            Username = username,
            Password = password
        };

        // Act
        var result = await _controller.Login(login);

        // Assert
        Assert.IsInstanceOfType(result, typeof(UnauthorizedResult));
    }

    [TestMethod]
    public async Task Login_ReturnsUnauthorized_WhenUserIsNull()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(
            HttpStatusCode.OK,
            content: "null"
        );

        var httpClient = new HttpClient(handler);

        _controller = new AuthController(
            _mockLogger.Object,
            _mockConfig.Object,
            httpClient
        );

        var login = new LoginModel
        {
            Username = username,
            Password = password
        };

        // Act
        var result = await _controller.Login(login);

        // Assert
        Assert.IsInstanceOfType(result, typeof(UnauthorizedResult));
    }

    [TestMethod]
    public async Task Login_ReturnsUnauthorized_WhenPasswordIsIncorrect()
    {
        // Arrange
        var user = new User
        {
            Username = username,
            PasswordHash = new PasswordHasher<User>()
                .HashPassword(null, password),
            Role = "Member"
        };

        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, user);
        var httpClient = new HttpClient(handler);

        _controller = new AuthController(
            _mockLogger.Object,
            _mockConfig.Object,
            httpClient
        );

        var login = new LoginModel
        {
            Username = username,
            Password = "WrongPassword"
        };

        // Act
        var result = await _controller.Login(login);

        // Assert
        Assert.IsInstanceOfType(result, typeof(UnauthorizedResult));
    }

    [TestMethod]
    public async Task Login_ReturnsOk_WhenCredentialsAreCorrect()
    {
        // Arrange
        var user = new User
        {
            Username = username,
            PasswordHash = new PasswordHasher<User>()
                .HashPassword(null, password),
            Role = "Member"
        };

        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, user);
        var httpClient = new HttpClient(handler);

        _controller = new AuthController(
            _mockLogger.Object,
            _mockConfig.Object,
            httpClient
        );

        var login = new LoginModel
        {
            Username = username,
            Password = password
        };

        // Act
        var result = await _controller.Login(login);

        // Assert
        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }
}
public class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly HttpResponseMessage _response;

    public MockHttpMessageHandler(
        HttpStatusCode statusCode,
        object? content = null)
    {
        _response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(
                content is string json
                    ? json
                    : System.Text.Json.JsonSerializer.Serialize(content),
                System.Text.Encoding.UTF8,
                "application/json"
            )
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(_response);
    }
}