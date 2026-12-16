using System.Text.Json.Serialization;
using ContributionSystem.Api.Data;
using ContributionSystem.Api.Dtos;
using ContributionSystem.Api.Jobs;
using ContributionSystem.Api.Middleware;
using ContributionSystem.Api.Services;
using ContributionSystem.Api.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Accept/return enums as readable strings ("Id", "EmploymentRecord") instead of numbers
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Default") ?? "Data Source=contributions.db"));

// Business rules live in appsettings.json so they can change without touching code
builder.Services.Configure<BenefitOptions>(builder.Configuration.GetSection(BenefitOptions.SectionName));
builder.Services.Configure<ContributionOptions>(builder.Configuration.GetSection(ContributionOptions.SectionName));

builder.Services.AddScoped<IValidator<RegisterMemberRequest>, RegisterMemberValidator>();
builder.Services.AddScoped<IValidator<AddVoluntaryContributionRequest>, VoluntaryContributionValidator>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IContributionService, ContributionService>();
builder.Services.AddScoped<BenefitCalculator>();
builder.Services.AddScoped<IEligibilityService, EligibilityService>();
builder.Services.AddScoped<IMonthlyJobRunner, MonthlyJobRunner>();

// Background job (runs inside the API process)
builder.Services.AddHostedService<MonthlyContributionJob>();

var app = builder.Build();

// Create the database and tables on startup (simple, no migrations needed for this project)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.MapControllers();

app.Run();