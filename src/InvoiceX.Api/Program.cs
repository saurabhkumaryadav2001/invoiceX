using System.Text.Json.Serialization;
using InvoiceX.Api.Data;
using InvoiceX.Api.Security;
using InvoiceX.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<InvoiceXDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton<ApiKeyHasher>();
builder.Services.AddScoped<TenantResolver>();
builder.Services.AddScoped<InvoicePdfService>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<InvoiceXDbContext>("sql");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseMiddleware<TenantApiKeyMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready");

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InvoiceXDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

public partial class Program;
