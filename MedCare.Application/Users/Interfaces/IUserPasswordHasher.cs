using MedCare.Domain.Users;

namespace MedCare.Application.Users.Interfaces;

public interface IUserPasswordHasher
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string password);
}
