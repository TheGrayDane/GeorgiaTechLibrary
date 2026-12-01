using Npgsql;

namespace GeorgiaTechLibrary.Seeder;
using Microsoft.Extensions.Configuration;

public class DbSeeder
{
    private string _connectionString = string.Empty;

    public DbSeeder(IConfiguration config)
    {
        if(!string.IsNullOrEmpty(config.GetConnectionString("UserPostgreSql")))
            _connectionString = config.GetConnectionString("UserPostgreSql");
    }

    public async Task Seed()
    {
         //await SetUpCustomers();
         await SetUpTables();
    }

    private async Task SetUpCustomers()
    {
        string sql = $@"CREATE TABLE UserLogIn (Id uuid PRIMARY KEY, Email VARCHAR(50), Password VARCHAR(100));";
        
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = await cmd.ExecuteNonQueryAsync();
        Console.WriteLine(result);
    }

    private async Task SetUpTables()
    {
        
    }
}