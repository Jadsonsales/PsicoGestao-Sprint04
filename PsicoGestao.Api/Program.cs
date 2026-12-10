using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var defaultDb = builder.Environment.IsProduction()
    ? "Data Source=/tmp/psico_clinica.db"
    : "Data Source=psico_clinica.db";

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? defaultDb;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PsicoGestão API v1");
    c.RoutePrefix = string.Empty; // Faz o Swagger abrir direto na URL raiz e em /swagger
});

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();