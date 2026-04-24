using BLL.Dtos;
using Domain.Entities;

namespace BLL.Mappers;

internal static class AuthMapper
{
    public static UserDto ToDto(this User u)
        => new(u.Id, u.Username, u.Email, u.Role, u.CreatedAt);
}
