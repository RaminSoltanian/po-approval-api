using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PoApproval.Api.Data;
using PoApproval.Api.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<CurrentUser>();

builder.Services
    // Rule 14 (401 first): RequireUserFilter must run before [ApiController]'s ModelStateInvalidFilter
    // (Order -2000), so an unknown user with a malformed body gets 401, not 400.
    .AddControllers(options => options.Filters.Add<RequireUserFilter>(RequireUserFilter.Order))
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// All errors (including unhandled exceptions and unmatched routes) are returned as ProblemDetails.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
