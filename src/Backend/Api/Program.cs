using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FableTodo.Api.BackgroundServices;
using FableTodo.Api.Endpoints;
using FableTodo.Application.Abstractions;
using FableTodo.Application.Activities;
using FableTodo.Application.Audit;
using FableTodo.Application.Auth;
using FableTodo.Application.Common.Events;
using FableTodo.Application.Notifications;
using FableTodo.Application.Tasks;
using FableTodo.Application.Workspaces;
using FableTodo.Domain.Tasks;
using FableTodo.Infrastructure.Auth;
using FableTodo.Infrastructure.Notifications;
using FableTodo.Infrastructure.Outbox;
using FableTodo.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// enum は camelCase 文字列でシリアライズする ("inProgress" など)
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ReminderService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<WorkspaceService>();
builder.Services.AddScoped<ActivityLogService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IWorkspaceAccess, WorkspaceAccess>();

// 監査ストリームと Undo: 監査は Outbox を通さず同一トランザクションで書く (ADR 0006)
builder.Services.AddScoped<TaskAuditRecorder>();
builder.Services.AddScoped<TaskUndoService>();
builder.Services.AddScoped<TaskHistoryService>();

// ドメインイベント: Outbox へ書き込み、OutboxBackgroundService が非同期にハンドラを実行する (ADR 0005)
// 同期実行に戻す場合は IDomainEventDispatcher を InlineDomainEventDispatcher に差し替える
builder.Services.AddScoped<DomainEventHandlerInvoker>();
builder.Services.AddScoped<IDomainEventDispatcher, OutboxDomainEventDispatcher>();
builder.Services.AddSingleton<DomainEventJsonSerializer>();
builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddHostedService<OutboxBackgroundService>();
builder.Services.AddScoped<IDomainEventHandler<TaskCreatedEvent>, TaskCreatedActivityLogHandler>();
builder.Services.AddScoped<IDomainEventHandler<TaskCreatedEvent>, TaskCreatedNotificationHandler>();
builder.Services.AddScoped<IDomainEventHandler<TaskStatusChangedEvent>, TaskStatusChangedActivityLogHandler>();
builder.Services.AddScoped<IDomainEventHandler<TaskStatusChangedEvent>, TaskCompletedNotificationHandler>();
builder.Services.AddScoped<IDomainEventHandler<TaskUpdatedEvent>, TaskUpdatedActivityLogHandler>();
builder.Services.AddScoped<IDomainEventHandler<TaskDeletedEvent>, TaskDeletedActivityLogHandler>();
builder.Services.AddScoped<IReminderNotifier, LoggingReminderNotifier>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddHostedService<ReminderBackgroundService>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateTaskRequestValidator>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration section is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
        };
    });
builder.Services.AddAuthorization();

const string devCorsPolicy = "DevCors";
builder.Services.AddCors(options =>
    options.AddPolicy(devCorsPolicy, policy =>
        policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseCors(devCorsPolicy);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapWorkspaceEndpoints();
app.MapTaskEndpoints();
app.MapActivityEndpoints();
app.MapNotificationEndpoints();

app.Run();

// WebApplicationFactory から参照するための宣言
public partial class Program;
