using System.Text.Json;
using System.Text.Json.Serialization;
using FableTodo.Api.BackgroundServices;
using FableTodo.Api.Endpoints;
using FableTodo.Application.Abstractions;
using FableTodo.Application.Tasks;
using FableTodo.Infrastructure.Notifications;
using FableTodo.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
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
builder.Services.AddScoped<IReminderNotifier, LoggingReminderNotifier>();
builder.Services.AddHostedService<ReminderBackgroundService>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateTaskRequestValidator>();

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

app.MapTaskEndpoints();

app.Run();

// WebApplicationFactory から参照するための宣言
public partial class Program;
