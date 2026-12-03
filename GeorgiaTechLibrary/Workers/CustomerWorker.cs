using GeorgiaTechLibrary.Models;
using Npgsql;

namespace GeorgiaTechLibrary.Workers;

public class CustomerWorker(IConfiguration config)
{
    public async Task<Customer> CustomerLogin(LoginRequest request)
    {
        var result = new Customer();

        string sql = $@"SELECT 
                            Id, 
                            Email 
                                FROM 
                            ""CustomerAccess"" 
                                WHERE Email = '{request.Email}' AND Password = '{request.HashedPassword}';";
        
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