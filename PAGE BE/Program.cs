using System.Text;
using FacebookApiBackend.Configuration;
using FacebookApiBackend.Middleware;
using FacebookApiBackend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using DotNetEnv;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/app-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Load configuration from appsettings.json
var appConfig = new AppConfig();
builder.Configuration.GetSection("Facebook").Bind(appConfig.Facebook);
builder.Configuration.GetSection("Jwt").Bind(appConfig.Jwt);

// Override with environment variables
appConfig.Facebook.AppId = Env.GetString("FACEBOOK_APP_ID", appConfig.Facebook.AppId);
appConfig.Facebook.AppSecret = Env.GetString("FACEBOOK_APP_SECRET", appConfig.Facebook.AppSecret);
appConfig.Facebook.PageAccessToken = Env.GetString("FACEBOOK_PAGE_ACCESS_TOKEN", appConfig.Facebook.PageAccessToken);
appConfig.Facebook.PageId = Env.GetString("FACEBOOK_PAGE_ID", appConfig.Facebook.PageId);
appConfig.Facebook.GraphApiBaseUrl = Env.GetString("FACEBOOK_GRAPH_API_URL", appConfig.Facebook.GraphApiBaseUrl);

appConfig.Jwt.Secret = Env.GetString("JWT_SECRET", appConfig.Jwt.Secret);
appConfig.Jwt.Issuer = Env.GetString("JWT_ISSUER", appConfig.Jwt.Issuer);
appConfig.Jwt.Audience = Env.GetString("JWT_AUDIENCE", appConfig.Jwt.Audience);
appConfig.Jwt.ExpirationHours = Env.GetInt("JWT_EXPIRATION_HOURS", appConfig.Jwt.ExpirationHours);

Log.Information("Facebook Page ID loaded: {PageId}", appConfig.Facebook.PageId);
Log.Information("Facebook App ID loaded: {AppId}", appConfig.Facebook.AppId);

// Register configuration
builder.Services.AddSingleton(appConfig.Facebook);
builder.Services.AddSingleton(appConfig.Jwt);

// Register services
builder.Services.AddSingleton<IAuthService, AuthService>();
builder.Services.AddSingleton<IUserService, InMemoryUserService>();

builder.Services.AddHttpClient<IFacebookService, FacebookService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// Add controllers
builder.Services.AddControllers()
    .AddNewtonsoftJson();

// Configure JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(appConfig.Jwt.Secret)),
        ValidateIssuer = true,
        ValidIssuer = appConfig.Jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = appConfig.Jwt.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
            {
                context.Response.Headers.Append("Token-Expired", "true");
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// Configure Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Facebook API Backend",
        Version = "v1",
        Description = "Backend proxy for Facebook Graph API with JWT authentication"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseErrorHandling();
app.UseRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Facebook API v1");
    });
}

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
   .WithName("HealthCheck")
   .WithOpenApi();

Log.Information("Facebook API Backend starting...");

app.Run();
