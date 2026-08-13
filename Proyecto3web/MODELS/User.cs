namespace Proyecto3web.MODELS;

// User es alguien en el sistema

public class User
{
    public string Id { get; set; } = string.Empty;
    
    public string Fullname { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string PasswordHash { get; set; } = string.Empty;
    
    public string Role { get; set; } = "user";
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
}