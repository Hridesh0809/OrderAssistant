using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OrderAssistant.Data;
using OrderAssistant.Messaging;
using OrderAssistant.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<IChatClient>(_ =>
{
    var url = builder.Configuration["Ollama:Url"]
        ?? throw new InvalidOperationException("Ollama:Url missing");
    var model = builder.Configuration["Ollama:Model"]
        ?? throw new InvalidOperationException("Ollama:Model missing");

    return new ChatClientBuilder(new OllamaApiClient(new Uri(url), model))
        .UseFunctionInvocation()
        .Build();
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<ChatHistoryStore>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddSingleton<OrderStatusProducer>();
builder.Services.AddHostedService<OrderStatusConsumer>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
