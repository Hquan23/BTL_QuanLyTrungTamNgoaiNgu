using DAL.Helper;
using Microsoft.Data.SqlClient;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký DatabaseHelper
builder.Services.AddScoped<IDatabaseHelper, DatabaseHelper>();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
//builder.Configuration.SetBasePath(builder.Environment.ContentRootPath).AddOcelot(); // single ocelot.json file in read-only mode
//builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
//await app.UseOcelot()

app.Run();
