using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Npgsql;
using RecipesApi.Models;

namespace RecipesApi.Controllers;

[Route("api/[controller]")]
public class RecipesController : ControllerBase
{
    private readonly string _connectionString;

    public RecipesController(IOptions<RecipeDbOptions> options)
    {
        _connectionString = options.Value.ConnectionString;
    }

    public ActionResult TestConnection()
    {
        Console.WriteLine("Testing connection...");
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            return Ok(new
            {
                message = "Connection successful"
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error testing connection: " + ex.Message);
            Console.WriteLine("StackTrace: " + ex.StackTrace);
            return StatusCode(500, "Error testing connection: " + ex.Message);
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Recipe>> GetRecipeById(int id)
    {
        Console.WriteLine("Getting recipe by id...");

        Recipe recipe;

        const string query = "SELECT r.id, " +
                             "r.name, " +
                             "r.cost " +
                             "FROM recipes AS r " +
                             "WHERE r.id = @recipeId ";

        try
        {
            await using NpgsqlConnection conn = await GetConnectionAsync();
            await using NpgsqlCommand cmd = new(query, conn);
            cmd.Parameters.AddWithValue("@recipeId", id);
            await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                recipe = new()
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Cost = reader.GetFloat(2)
                };
            }
            else
            {
                return NotFound(new
                {
                    message = $"Recipe with id {id} not found."
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting recipe by id ({id}): " + ex.Message);
            Console.WriteLine("StackTrace: " + ex.StackTrace);
            return StatusCode(500, "Error getting recipe by id: " + ex.Message);
        }

        return Ok(recipe);
    }


    [HttpGet("realtime-search/{name}")]
    public async Task<ActionResult<IEnumerable<RealTimeSearchRecipe>>> GetRecipesByNameSearch(string name)
    {
        List<RealTimeSearchRecipe> recipeNames = [];

        string query =
            "SELECT " +
            "id, " +
            "name " +
            "FROM recipes " +
            "WHERE name ILIKE @searchParam " +
            "ORDER BY name ILIKE @searchParamPriority DESC, " +
            "name ILIKE @searchParam DESC, " +
            "name " +
            "LIMIT 10";

        try
        {
            await using var conn = await GetConnectionAsync();
            await using var cmd = new NpgsqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@searchParam", $"%{name}%");
            cmd.Parameters.AddWithValue("@searchParamPriority", $"{name}%");
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                recipeNames.Add(new RealTimeSearchRecipe
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error getting search recipes: " + ex.Message);
            Console.WriteLine("StackTrace: " + ex.StackTrace);
            return StatusCode(500, "Error getting search recipes" + ex.Message);
        }

        return Ok(recipeNames);
    }

    private async Task<NpgsqlConnection> GetConnectionAsync()
    {
        // Console.WriteLine("Getting connection...");
        NpgsqlConnection connection = new(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}