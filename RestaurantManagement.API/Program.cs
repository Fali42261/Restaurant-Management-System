using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SwapDigit.Application;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Configuration;
using SwapDigit.Infrastructure;
using SwapDigit.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SwapDigit Restaurant Management API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT access token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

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
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var ownerValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var versionValue = context.Principal?.FindFirstValue("token_version");
                if (!Guid.TryParse(ownerValue, out var ownerId) ||
                    !int.TryParse(versionValue, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var tokenVersion))
                {
                    context.Fail("The access token is missing its owner or session version.");
                    return;
                }

                var owners = context.HttpContext.RequestServices.GetRequiredService<IOwnerAccountRepository>();
                var owner = await owners.GetByIdAsync(ownerId, context.HttpContext.RequestAborted);
                if (owner is null || !owner.IsActive || owner.TokenVersion != tokenVersion)
                    context.Fail("This session has expired or has been signed out. Please sign in again.");
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SwapDigit API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(ApiConfiguration.Routes.HealthCheck);
app.Run();

public partial class Program { }
