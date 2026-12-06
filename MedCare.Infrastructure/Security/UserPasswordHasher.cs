using MedCare.Application.Users.Interfaces;
using MedCare.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace MedCare.Infrastructure.Security;

public class UserPasswordHasher : IUserPasswordHasher
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public string HashPassword(User user, string password)
    {
        return _passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(user,user.PasswordHash,password);

        return result != PasswordVerificationResult.Failed;
    }
}
