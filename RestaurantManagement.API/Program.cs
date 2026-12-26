using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SwapDigit.Application;
using SwapDigit.Application.Configuration;
using SwapDigit.Infrastructure;
using SwapDigit.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();

var signingKey = builder.Configuration[ApiConfiguration.Keys.JwtSigningKey];
if (string.IsNullOrWhiteSpace(signingKey) ||
    Encoding.UTF8.GetByteCount(signingKey) < ApiConfiguration.Defaults.MinimumSigningKeyLength)
{
    throw new InvalidOperationException(
        $"Configure {ApiConfiguration.Keys.JwtSigningKey} with a secret of at least {ApiConfiguration.Defaults.MinimumSigningKeyLength} bytes using User Secrets or environment variables.");
}

var issuer = builder.Configuration[ApiConfiguration.Keys.Issuer] ?? ApiConfiguration.Defaults.Issuer;
var audience = builder.Configuration[ApiConfiguration.Keys.Audience] ?? ApiConfiguration.Defaults.Audience;
var validationKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = validationKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(ApiConfiguration.Defaults.JwtClockSkewMinutes)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(ApiConfiguration.Routes.HealthCheck);
app.Run();

public partial class Program { }
