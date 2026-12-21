using GeorgiaTechLibrary.Models;
using Npgsql;

namespace GeorgiaTechLibrary.Workers;

public class UserWorker(IConfiguration config)
{
    public async Task<Customer> CustomerLogin(LoginRequest request)
    {
        var result = new Customer();

        string sql = $@"SELECT 
                            Id, 
                            Email 
                                FROM 
                            customer_access
                                WHERE email = '{request.Email}' AND password = '{request.HashedPassword}';";
        
        await using var dataSource = NpgsqlDataSource.Create(config.GetConnectionString("CustomerLogin"));
        await using var cmd = dataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            result.CustomerId = reader.GetGuid(0);
            result.Email = reader.GetString(1);
        }
        
        return result;
    }
}