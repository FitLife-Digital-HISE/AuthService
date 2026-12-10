using Scalar.AspNetCore;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NLog;
using NLog.Web;
using VaultSharp;
using VaultSharp.V1.AuthMethods;
using VaultSharp.V1.AuthMethods.UserPass;

var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

logger.Info("start AuthService");

try
{
    DotNetEnv.Env.Load();
    var builder = WebApplication.CreateBuilder(args);

    string vaultAddress = Environment.GetEnvironmentVariable("VAULT_ADDRESS")!;
    string vaultUsername = Environment.GetEnvironmentVariable("VAULT_USERNAME")!;
    string vaultPassword = Environment.GetEnvironmentVariable("VAULT_PASSWORD")!;

    IAuthMethodInfo authMethod = new UserPassAuthMethodInfo(vaultUsername, vaultPassword);
    var vaultClientSettings = new VaultClientSettings(vaultAddress, authMethod)
    {
        Namespace = null,
    };
    IVaultClient vaultClient = new VaultClient(vaultClientSettings);
    var vaultSecret = await vaultClient.V1.Secrets.KeyValue.V2
        .ReadSecretAsync("fitlife", mountPoint: "secret");
    
    //from vault
    string mySecret = vaultSecret.Data.Data["Secret"].ToString()!;
    string myIssuer = vaultSecret.Data.Data["Issuer"].ToString()!;
    
    // to application
    builder.Configuration["Secret"] = mySecret;
    builder.Configuration["Issuer"] = myIssuer;

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters()
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = myIssuer,
                ValidAudience = "http://localhost",
                IssuerSigningKey =
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(mySecret))
            };
        });

    // Add services to the container.
    builder.Services.AddControllers();
    builder.Services.AddHttpClient();
    builder.Services.AddOpenApi();

    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    // Start Scalar webUI (default: /scalar/v1)
    app.MapScalarApiReference();

    app.UseHttpsRedirection();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Stopped program because of exception");
    throw;
}
finally
{
    NLog.LogManager.Shutdown();
}