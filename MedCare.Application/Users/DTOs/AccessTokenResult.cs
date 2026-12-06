namespace MedCare.Application.Users.DTOs;

public class AccessTokenResult
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
