using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi; 
using PennyMonster.Data;
using PennyMonster.Middleware;
using PennyMonster.Services;
using PennyMonster.Validators;
using PennyMonster.Workers;
using Serilog;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;

namespace PennyMonster
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, loggerConfig) =>
            {
                loggerConfig
                    .ReadFrom.Configuration(context.Configuration)
                    .WriteTo.Console()
                    // This creates a new file every day! (e.g., logs/log-20240401.txt)
                    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day);
            });

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],

                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],

                        ValidateLifetime = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
                        ValidateIssuerSigningKey = true,

                        ClockSkew = TimeSpan.FromMinutes(5)
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            Console.WriteLine("❌ TOKEN REJECTED: " + context.Exception.Message);
                            return Task.CompletedTask;
                        },
                        OnChallenge = context =>
                        {
                            Console.WriteLine("⚠️ AUTHORIZATION CHALLENGED: " + context.Error + " " + context.ErrorDescription);
                            return Task.CompletedTask;
                        }
                    };
                });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "PennyMonster API", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http, 
                    Scheme = "bearer",  
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token only. Swagger will prepend 'Bearer ' automatically."
                });

                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer"), new List<string>() }
    });
            });

            builder.Services.AddDbContext<PennyMonsterContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<ITransactionService, TransactionService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IUserService, UserService>();


            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                });

            builder.Services.AddValidatorsFromAssemblyContaining<TransactionCreateDtoValidator>();
            builder.Services.AddAuthorization();

            // --- DEPENDENCY INJECTION ---

            builder.Services.AddRateLimiter(options =>
            {
                // Return a 429 Too Many Requests status code
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // What happens when a user gets blocked? We return a clean JSON message.
                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.ContentType = "application/json";
                    await context.HttpContext.Response.WriteAsync(
                        "{\"status\": 429, \"title\": \"Too Many Requests\", \"detail\": \"You have exceeded your API limit. Please try again in a minute.\"}",
                        cancellationToken: token);
                };

                // Create a policy named "TokenLimit"
                options.AddPolicy("TokenLimit", httpContext =>
                {
                    // Try to get the UserId from the JWT. If they aren't logged in, fall back to their IP address.
                    var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                                 ?? httpContext.Connection.RemoteIpAddress?.ToString()
                                 ?? "anonymous";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: userId,
                        factory: partition => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 100, // Maximum 100 requests...
                            Window = TimeSpan.FromMinutes(1), // ...per 1 minute
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0 // Do not queue excess requests, reject them immediately
                        });
                });
            });

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddHealthChecks()
                .AddSqlServer(connectionString, name: "SQL Server");

            builder.Services.AddHostedService<DailyStatusWorker>();


            builder.Services.AddOutputCache(options =>
            {
                // Create a specific policy named "UserIsolatedCache"
                options.AddPolicy("UserIsolatedCache", policyBuilder =>
                    policyBuilder
                        .Expire(TimeSpan.FromSeconds(60)) 
                                                          
                        .VaryByValue(context =>
                        {
                            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
                            return new KeyValuePair<string, string>("UserId", userId);
                        })
                );
            });

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseSerilogRequestLogging();

            app.UseMiddleware<GlobalExceptionMiddleware>();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseRateLimiter();

            app.UseOutputCache();

            app.MapHealthChecks("/api/health", new HealthCheckOptions
            {
                ResponseWriter = async (context, report) =>
                {
                    context.Response.ContentType = "application/json";

                    var response = new
                    {
                        Status = report.Status.ToString(),
                        Checks = report.Entries.Select(e => new
                        {
                            Component = e.Key,
                            Status = e.Value.Status.ToString(),
                            Description = e.Value.Description
                        }),
                        Duration = report.TotalDuration
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(response));
                }
            });

            app.MapControllers();

            app.Run();
        }
    }
}