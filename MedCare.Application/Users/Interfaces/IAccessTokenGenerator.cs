using MedCare.Application.Users.DTOs;
using MedCare.Domain.Users;

namespace MedCare.Application.Users.Interfaces;

public interface IAccessTokenGenerator
{
    AccessTokenResult GenerateToken(User user,IReadOnlyCollection<string> roles,IReadOnlyCollection<string> permissions);
}
