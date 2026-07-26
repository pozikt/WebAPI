using Microsoft.EntityFrameworkCore;
using TimescaleApi.Data;
using TimescaleApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Timescale API",
        Version = "v1",
        Description = "WebAPI для загрузки CSV с timescale-данными и получения агрегированных результатов."
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICsvParser, CsvParser>();
builder.Services.AddScoped<IResultsAggregator, ResultsAggregator>();
builder.Services.AddScoped<ICsvProcessingService, CsvProcessingService>();
builder.Services.AddScoped<IQueryService, QueryService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Timescale API v1");
    options.RoutePrefix = string.Empty;
});

app.MapControllers();

app.Run();

public partial class Program;
