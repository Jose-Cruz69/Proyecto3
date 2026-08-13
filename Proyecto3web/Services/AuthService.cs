using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Proyecto3web.MODELS;

namespace Proyecto3web.Services;

public class AuthService
{
    private readonly FirebaseService _firebaseService;
    private readonly IConfiguration _configuration;
    
    public AuthService(FirebaseService firebaseService, IConfiguration configuration)
    {
        _firebaseService = firebaseService;
        _configuration = configuration;
    }
    
    // Asincrona - Sincrona
    
    public async Task<User> Register(RegisterDto registerDto)
    {
        var collection = _firebaseService.GetCollection("user");
        var existing = await collection
            .WhereEqualTo(fieldPath:"Email", registerDto.Email)
            .GetSnapshotAsync();
        
        // Validar que no exista el mismo correo
        if(existing.Count > 0)
            throw new Exception("Ya existe un usuario con ese correo");
        // Crear un objeto
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Fullname = registerDto.FullName,
            Email = registerDto.Email,
            PasswordHash = HashPassword(registerDto.Password),
            Role = "user",
            CreatedAt = DateTime.UtcNow
        };

        await collection.Document(user.Id).SetAsync(new Dictionary<string, object>

        {

            { "Id", user.Id },

            { "FullName", user.Fullname },

            { "Email", user.Email },

            { "PasswordHash", user.PasswordHash },

            { "Role", user.Role },

            { "CreatedAt", user.CreatedAt },



        });
        return user;
    }

    public async Task<string> Login(LoginDto loginDto)
    {
        var collection = _firebaseService.GetCollection("user");
        var snapshot = await collection
            .WhereEqualTo(fieldPath:"Email", loginDto.Email)
            .GetSnapshotAsync();
        
        if(snapshot.Count == 0)
            throw new Exception("Credenciales son Invalidas");
        
        var doc = snapshot.Documents[0];
        var data = doc.ToDictionary();

        var user = new User
        {
            Id = data["Id"].ToString()!,
            Fullname = data["Fullname"].ToString()!,
            Email = data["Email"].ToString()!,
            PasswordHash = data["PasswordHash"].ToString()!,
            Role = data["Role"].ToString()!,
            CreatedAt = ((Google.Cloud.Firestore.Timestamp)data["CreatedAt"]).ToDateTime()
        };

        if (!VerifyPasswordHash(loginDto.Password, user.PasswordHash))
            throw new Exception("Credenciales son Invalidas");
        
        return GenerateToken(user);
    }

    private string GenerateToken(User user)
    {
        // Claims
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),

        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!)
        );
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddHours(1),
            signingCredentials: creds);
        
        return new JwtSecurityTokenHandler().WriteToken(token);
    }


    private string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }

    private bool VerifyPasswordHash(string password, string hash)
    {
        return HashPassword(password) ==  hash;
    }
}