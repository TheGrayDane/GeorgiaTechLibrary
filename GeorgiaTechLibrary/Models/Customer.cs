using System.Security.Cryptography;
using System.Text;
using Npgsql;
using Microsoft.Extensions.Configuration;

namespace GeorgiaTechLibrary.Models;

public class Customer
{
    public Guid CustomerId { get; set; }
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Adress { get; set; }
    public string City { get; set; }
    public string PostalCode { get; set; }
    public string State { get; set; }
    public string Country { get; set; }
    public string PhoneNumber { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string HashedPassword => PasswordHasher.HashPassword(this.Password);
}

internal static class PasswordHasher
{
    internal static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();

        var bytes = Encoding.UTF8.GetBytes(password);

        var hash = sha256.ComputeHash(bytes);

        return Convert.ToBase64String(hash);
    }

    public static bool VerifyPassword(string password, string hashedPassword)
    {
        var hashedInputPassword = HashPassword(password);
        return hashedInputPassword == hashedPassword;
    }
}