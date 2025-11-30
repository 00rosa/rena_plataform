using Rena.Application.DTOs.Users;
using Rena.Application.Users;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Rena.Application.Interfaces;

public interface IUserService
{
    Task<UserDto?> GetUserByIdAsync(Guid id);
    Task<IEnumerable<UserDto>> GetAllUsersAsync(); // ✅ CORREGIDO: Devuelve IEnumerable<UserDto>
    Task<AuthResponseDto> RegisterUserAsync(RegisterDto registerDto);
    Task<AuthResponseDto> LoginAsync(LoginDto loginDto);
    Task<UserDto> UpdateUserProfileAsync(Guid id, UpdateUserDto updateUserDto);
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto changePasswordDto);
    Task<bool> DeleteUserAsync(Guid userId);
}