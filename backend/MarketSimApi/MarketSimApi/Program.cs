using MarketSimApi.Application;
using MarketSimApi.Application.Implementations;
using MarketSimApi.Exceptions;
using MarketSimApi.Hubs;
using MarketSimApi.Infrastructure;
using MarketSimApi.Sessions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    // Bind/emit enums by name as well as number — the builder UI sends policy enums as strings
    // (e.g. "Fixed"); the converter still accepts the numeric form existing callers use.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSignalR();
// Shared live markets behind SessionHub — one host for the process so all connections see the
// same running session registries.
builder.Services.AddSingleton<SessionHost>();
// The start-session interactor terminates a user's previous run through this port; it's the same
// host instance, which is where the live markets and active-session claims live.
builder.Services.AddSingleton<MarketSimApi.Application.Abstractions.ISessionTerminator>(
    sp => sp.GetRequiredService<SessionHost>());
builder.Services.Configure<ApiBehaviorOptions>(o =>
    o.SuppressModelStateInvalidFilter = true); // Let our handler shape the response

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
// Enables the authorization pipeline UseAuthorization() drives and role checks like
// [Authorize(Roles = "Admin")]. Idempotent — safe alongside the framework's own registration.
builder.Services.AddAuthorization();
// Bind JWT settings. Non-secret values come from appsettings; SigningKey is layered in
// from user-secrets (dev) or env var / secret store (prod) — same code, different source.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey),
        "Jwt:SigningKey is missing. In Development set it via user-secrets (Manage User Secrets); in Production via env var / vault.")
    .ValidateOnStart();

var _Jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _Jwt.Issuer,         
            ValidateAudience = true,
            ValidAudience = _Jwt.Audience,      
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_Jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30) // default is 5 min;
        };

        // SignalR websockets can't carry an Authorization header, so the client sends the JWT
        // as an access_token query parameter; lift it into the bearer pipeline for hub paths
        // only. This is how a hub connection gets a user identity (portfolios hang off it).
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var _AccessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(_AccessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = _AccessToken;

                return Task.CompletedTask;
            }
        };
    });


// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.

// Routes unhandled exceptions through the registered IExceptionHandler(s), e.g.
// GlobalExceptionHandler. Without this, AddExceptionHandler<>() is never invoked.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();   // ← add this: validates the token, builds User
app.UseAuthorization();    // ← already here: enforces [Authorize] using that User
app.UseHttpsRedirection();

app.MapControllers();
app.MapHub<SessionHub>("/hubs/session");

app.Run();
