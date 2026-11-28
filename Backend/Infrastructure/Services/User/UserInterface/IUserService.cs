using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.AuthDTOs;
using Domain.DTOs.UserDTOs;
using Domain.Filter;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Users.Interfaces;

public interface IUserService
{
    Task<Response<GetUserDTO>> GetUserByIdAsync(string id);
    Task<Response<GetUserDTO>> GetCurrentUserAsync();
    Task<PagedResponse<GetUserDTO>> GetUsersByRoleAsync(string role, ValidFilter page);
    Task<Response<GetUserDTO>> UpdateUserAsync(string id, UpdateUserDTO dto);
    Task<Response<GetUserDTO>> UpdateMyProfileAsync(UpdateUserDTO dto);
    Task<Response<bool>> DeleteUserAsync(string id);
    Task<Response<bool>> ChangeUserRoleAsync(string userId, string newRole);
    Task<Response<bool>> LockUserAsync(string userId);
    Task<Response<bool>> UnlockUserAsync(string userId);
    Task<PagedResponse<GetUserDTO>> GetUsersAsync(UserFilter filter); // админ — список с фильтрами
    Task<Response<GetUserDTO>> UploadAvatarAsync(IFormFile file);
    Task<Response<bool>> ChangeMyPasswordAsync(PasswordChangeDTOs dto);
    Task<Response<List<UserSearchDTO>>> SearchUsersAsync(string query);
}