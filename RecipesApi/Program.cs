using RecipesApi.Controllers;
using RecipesApi.Models;

namespace RecipesApi;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Configuration.AddEnvironmentVariables();

        string? urls = builder.Configuration["ASPNETCORE_URLS"];
        if (string.IsNullOrEmpty(urls)) throw new InvalidOperationException("No ASPNETCORE_URLS configured.");
        builder.WebHost.UseUrls(urls);

        string expensesHost = builder.Configuration["ASPNETCORE_EXPENSES_URLS"] ??
                              throw new InvalidOperationException("No ASPNETCORE_EXPENSES_URLS configured.");

        string? connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRING");
        if (string.IsNullOrEmpty(connectionString))
            throw new InvalidOperationException("No CONNECTION_STRING configured.");

        builder.Services.Configure<RecipeDbOptions>(options =>
        {
            options.ConnectionString = connectionString;
        });

        // Add services to the container.
        builder.Services.AddControllers();

        builder.Services.AddSwaggerGen();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(
                "AllowSpecificOrigins",
                policyBuilder =>
                {
                    policyBuilder
                        .WithOrigins(
                            "http://10.122.18.67:8090",
                            expensesHost
                        )
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .WithExposedHeaders("Content-Disposition");
                }
            );
        });

        var app = builder.Build();

        app.UseCors("AllowSpecificOrigins");

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.UseSwagger();
        app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "Blazor API V1"); });

        app.MapControllers();

        app.MapStaticAssets();

        app.Run();
    }
}

