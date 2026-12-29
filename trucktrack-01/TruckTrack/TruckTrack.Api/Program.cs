using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Text.Json.Serialization;
using TruckTrack.Api.Hubs;
using TruckTrack.Api.Middleware;
using TruckTrack.Api.Services;
using TruckTrack.Core.DTOs.Users;
using TruckTrack.Core.Interfaces;
using TruckTrack.Core.Interfaces.Services;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Repositry;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;
using TruckTrack.Core.Settings;
using TruckTrack.Core.Storage;
using TruckTrack.Core.Validators;
using TruckTrack.Core.Validators.Users;
using TruckTrack.Infra.Data;
using TruckTrack.Infra.Repositories;
using TruckTrack.Infra.Repository;
using TruckTrack.Infra.Security;
using TruckTrack.Infra.Service;
using TruckTrack.Infra.Storage;

namespace TruckTrack.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. Controllers & Validation
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });
            builder.Services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });
            builder.Services.AddValidatorsFromAssemblyContaining<CreateTripValidator>();

            // 2. Database (PostgreSQL)
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            // 3. Application Repositories & Services
            builder.Services.AddScoped<IAuditLogService, AuditLogService>();
            builder.Services.AddScoped<ITripRepository, TripRepository>();
            builder.Services.AddScoped<ITripService, TripService>();

            builder.Services.AddScoped<ILocationPingRepository, LocationPingRepository>();
            builder.Services.AddScoped<ILocationPingService, LocationPingService>();

            builder.Services.Configure<SmtpSettings>(
                builder.Configuration.GetSection(SmtpSettings.SectionName));
            builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
            builder.Services.AddScoped<IEmailService, MailKitEmailService>();
            builder.Services.AddScoped<INotificationNotifier, SignalRNotificationNotifier>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IAlertRepository, AlertRepository>();
            builder.Services.AddScoped<IAlertService, AlertService>();
            builder.Services.AddScoped<ITripReportService, TripReportService>();
            builder.Services.AddScoped<IExcelExportService, ExcelExportService>();

            builder.Services.AddScoped<ITruckService, TruckService>();
            builder.Services.AddScoped<ITruckRepository, TruckRepository>();

            builder.Services.AddScoped<IImageService, LocalImageService>();

            builder.Services.AddScoped<IZoneRepository, ZoneRepository>();
            builder.Services.AddScoped<IZoneService, ZoneService>();

            builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
            builder.Services.AddScoped<IDashboardService, DashboardService>();

            builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
            builder.Services.AddScoped<ICustomerService, CustomerService>();

            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IValidator<CreateUserDto>, CreateUserDtoValidator>();

            builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            builder.Services.AddScoped<IAuthService, AuthService>();

            builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

            builder.Services.Configure<GeminiSettings>(
                builder.Configuration.GetSection(GeminiSettings.SectionName));
            builder.Services.AddSingleton<IPodVerificationQueue, ChannelPodVerificationQueue>();
            builder.Services.AddSingleton<IPodFileReader, LocalPodFileReader>();
            builder.Services.AddHttpClient<IPodVerificationClient, GeminiPodVerificationClient>();
            builder.Services.AddHostedService<PodVerificationWorker>();

            // 4. SignalR & CORS
            var configuredOrigin = builder.Configuration["FrontendBaseUrl"];
            var allowedOrigin = string.IsNullOrWhiteSpace(configuredOrigin)
                ? "http://localhost:4200"
                : configuredOrigin.TrimEnd('/');

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("FrontendPolicy", policy =>
                {
                    policy.WithOrigins(allowedOrigin)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            builder.Services.AddSignalR();
            builder.Services.AddScoped<ILocationNotifier, SignalRLocationNotifier>();

            // 5. JWT Authentication & Authorization (with SignalR Query String Token Support)
            var jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is not configured. Set it using dotnet user-secrets.");

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

            builder.Services.AddAuthorization();

            // 6. Swagger / OpenAPI with JWT "Authorize" Button
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "TruckTrack API",
                    Version = "v1",
                    Description = "Truck Tracking & Dispatch System API"
                });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token below (without 'Bearer ' prefix)."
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

            // 7. Global Exception Handler
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            var app = builder.Build();

            // 8. HTTP Request Pipeline
            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "TruckTrack API v1");
                });
            }

            app.UseHttpsRedirection();

            // Serve uploaded images (POD photos, truck photos, avatars) from wwwroot
            app.UseStaticFiles();

            app.UseCors("FrontendPolicy");

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseMiddleware<MustChangePasswordMiddleware>();

            app.MapControllers();
            app.MapHub<LocationHub>("/hubs/location");
            app.MapHub<NotificationHub>("/hubs/notifications");

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await dbContext.Database.MigrateAsync();
                await DbSeeder.SeedAsync(dbContext);
            }

            app.Run();
        }
    }
}