using System.Text.Json;
using System.Text.Json.Serialization;
using FlixFind.Api.Tags;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Enums travel as camelCase text ("contentWarning"), never numbers, in JSON and in the OpenAPI document.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddDbContext<FlixFindDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("FlixFind")
        ?? throw new InvalidOperationException("Missing connection string ConnectionStrings:FlixFind.")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var api = app.MapGroup("/api");
api.MapTagEndpoints();

app.Run();
