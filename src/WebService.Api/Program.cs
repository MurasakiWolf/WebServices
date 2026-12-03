using Microsoft.EntityFrameworkCore;
using WebService.Application.Core;
using WebService.Application.Core.Mapping;
using WebService.Application.Events.Queries;
using WebService.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));

});
builder.Services.AddCors();
builder.Services.AddMediatR(opt =>
opt.RegisterServicesFromAssemblyContaining<GetEventList.Handler>()
);
builder.Services.AddMapper(typeof(MappingProfiles).Assembly);

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseCors(opt => opt
.AllowAnyHeader()
.AllowAnyMethod()
.WithOrigins("http://localhost:3000", "https://localhost:3000"));
if (app.Environment.IsDevelopment()) { }

using var scope = app.Services.CreateScope();
var services = scope.ServiceProvider;
try
{
    var context = services.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();
    await DbInitializer.SeedDataAsync(context);
}
catch (Exception ex)
{
    var logger = services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "An error occured during database migration.");

}

app.MapControllers();

app.Run();
