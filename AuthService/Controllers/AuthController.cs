using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthService.Models;
using System.Net.Http;
using System.Net.Http.Json;
using System.Diagnostics;
using Microsoft.AspNetCore.Identity;

namespace AuthService.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly ILogger<AuthController> _logger;
    private readonly IConfiguration _config;
    private readonly HttpClient _httpClient;

    public AuthController(ILogger<AuthController> logger, IConfiguration config,  HttpClient httpClient)
    {
        _config = config;
        _logger = logger;
        _httpClient = httpClient;
        
        var hostName = System.Net.Dns.GetHostName();
        var ips = System.Net.Dns.GetHostAddresses(hostName);
        var _ipaddr = ips.First().MapToIPv4().ToString();
        _logger.LogInformation(1, $"AuthService responding from {_ipaddr}");

    }

    private string GenerateJwtToken(string username, string role)
    {
        var securityKey =
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Secret"]));
        var credentials =
            new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, username), //et nøgle/værdi-par med oplysninger om brugeren, som bliver en del af tokenets payload
            //man kan også tilføje flere clains som fx rolle: ClaimsTypes.Role
            new Claim(ClaimTypes.Role, role)
        };
        var token = new JwtSecurityToken(
            _config["Issuer"],
            "http://localhost",
            claims,
            expires: DateTime.Now.AddYears(1),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    
    [HttpGet("version")]
    public IActionResult GetVersion()
    {
        var version = FileVersionInfo
            .GetVersionInfo(typeof(Program).Assembly.Location)
            .ProductVersion;
        
        _logger.LogInformation("AuthService version requested. Version: {Version}", version);
       
        return Ok(new
        {
            Service = "AuthService",
            Version = version
        });
    }
    
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel login)
    {
        _logger.LogInformation("Login attempt for user: {Username}", login.Username);
        
        var userServiceUrl = _config["UserService:BaseUrl"]; //den henter den adresse vi har puttet i appsettings
        var response = await _httpClient.GetAsync($"{userServiceUrl}/User/username/{login.Username}"); // lav en get fra userservice som spørg om username
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "User not found or UserService returned an unsuccessful response for:" +
                " {Username}. StatusCode: {StatusCode}", login.Username, response.StatusCode);
            
            return Unauthorized();
        }
        
        var user = await response.Content.ReadFromJsonAsync<User>();
        if (user == null)
        {
            _logger.LogWarning("UserService returned null for user: {Username}", login.Username);
            
            return Unauthorized();
        }
        var hasher = new PasswordHasher<User>();
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, login.Password); //bruger aspnets egen password hash - kan være vi skal lave det om senere
        if (result == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Invalid password for user: {Username}", login.Username);
            
            return Unauthorized();
        }
        var token = GenerateJwtToken(user.Username, user.Role);
        
        _logger.LogInformation("Login successful for user: {Username}", login.Username);
        
        return Ok(new { token }); // her udesendes den string"token" som oprettes sammen med resspons 200
    }

}
