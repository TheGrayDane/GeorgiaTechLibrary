namespace GeorgiaTechLibrary.Models;

public class RabbitMQOptions
{
    public string Hostname { get; set; } = string.Empty;
    public int PortNumber { get; set; }
    public string VirtualHost { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}