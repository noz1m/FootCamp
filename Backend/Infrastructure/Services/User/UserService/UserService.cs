using Domain.Pagination;
using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.AuthDTOs;
using Domain.DTOs.UserDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.Helpers;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.Users.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Users.Services;

public class UserService(
    Infrastructure.Storage.IFileStorage fileStorage,
    IUserRepository userRepository,
    UserManager<ApplicationUser> userManager,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<UserService> logger,
    IMapper mapper) : IUserService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // ===== Вспомогательный метод: маппинг + подгрузка роли =====
    private async Task<GetUserDTO> MapWithRoleAsync(ApplicationUser user)
    {
        var dto = mapper.Map<GetUserDTO>(user);
        var roles = await userManager.GetRolesAsync(user);
        dto.Role = roles.FirstOrDefault() ?? "User";
        return dto;
    }

    private async Task<List<GetUserDTO>> MapListWithRolesAsync(List<ApplicationUser> users)
    {
        var DTOs = new List<GetUserDTO>();
        foreach (var user in users)
            DTOs.Add(await MapWithRoleAsync(user));
        return DTOs;
    }



    public async Task<Response<GetUserDTO>> GetUserByIdAsync(string id)
    {
        try
        {
            var user = await userRepository.GetByIdAsync(id);
            if (user == null)
                return Response<GetUserDTO>.Fail("User not found.", HttpStatusCode.NotFound);

            var dto = await MapWithRoleAsync(user);

            var cacheKey = CacheKeys.UserProfile(id);
            await cache.SetAsync(cacheKey, dto, TimeSpan.FromHours(1));

            return Response<GetUserDTO>.Success(dto, "User retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user with id: {Id}", id);
            return Response<GetUserDTO>.Fail("Failed to retrieve user.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetUserDTO>> GetCurrentUserAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetUserDTO>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var cacheKey = CacheKeys.UserProfile(userId);
            var cached = await cache.GetAsync<GetUserDTO>(cacheKey);
            if (cached != null)
            {
                logger.LogInformation("Current user {UserId} retrieved from cache.", userId);
                return Response<GetUserDTO>.Success(cached, "Profile retrieved successfully.");
            }

            var user = await userRepository.GetByIdAsync(userId);
            if (user == null)
                return Response<GetUserDTO>.Fail("User not found.", HttpStatusCode.NotFound);

            var dto = await MapWithRoleAsync(user);
            await cache.SetAsync(cacheKey, dto, TimeSpan.FromHours(1));

            return Response<GetUserDTO>.Success(dto, "Profile retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting current user");
            return Response<GetUserDTO>.Fail("Failed to retrieve profile.", HttpStatusCode.InternalServerError);
        }
    }

    public Task<PagedResponse<GetUserDTO>> GetUsersByRoleAsync(string role, ValidFilter page) =>
        GetUsersAsync(new UserFilter { Role = role, PageNumber = page.PageNumber, PageSize = page.PageSize });

    public async Task<Response<GetUserDTO>> UpdateUserAsync(string id, UpdateUserDTO dto)
    {
        try
        {
            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(id);
            if (user == null)
                return Response<GetUserDTO>.Fail("User not found.", HttpStatusCode.NotFound);

            mapper.Map(dto, user);
            await userRepository.UpdateAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(id));

            var updated = await userRepository.GetByIdAsync(id);
            var resultDto = await MapWithRoleAsync(updated!);
            return Response<GetUserDTO>.Success(resultDto, "User updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating user with id: {Id}", id);
            return Response<GetUserDTO>.Fail("Failed to update user.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetUserDTO>> UpdateMyProfileAsync(UpdateUserDTO dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetUserDTO>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<GetUserDTO>.Fail("User not found.", HttpStatusCode.NotFound);

            mapper.Map(dto, user);
            await userRepository.UpdateAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(userId));

            var updated = await userRepository.GetByIdAsync(userId);
            var resultDto = await MapWithRoleAsync(updated!);
            return Response<GetUserDTO>.Success(resultDto, "Profile updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating profile");
            return Response<GetUserDTO>.Fail("Failed to update profile.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteUserAsync(string id)
    {
        try
        {
            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(id);
            if (user == null)
                return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

            await userRepository.DeleteAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(id));

            return Response<bool>.Success(true, "User deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting user with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete user.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ChangeUserRoleAsync(string userId, string newRole)
    {
        try
        {
            var validRoles = new[] { "Admin", "Manager", "User" };
            if (!validRoles.Contains(newRole))
                return Response<bool>.Fail($"Invalid role. Valid roles: {string.Join(", ", validRoles)}", HttpStatusCode.BadRequest);

            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

            var currentRoles = await userManager.GetRolesAsync(user);
            await userManager.RemoveFromRolesAsync(user, currentRoles);
            await userManager.AddToRoleAsync(user, newRole);
            await cache.RemoveAsync(CacheKeys.UserProfile(userId));

            return Response<bool>.Success(true, $"User role changed to '{newRole}' successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while changing role for user: {UserId}", userId);
            return Response<bool>.Fail("Failed to change user role.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> LockUserAsync(string userId)
    {
        try
        {
            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

            if (!user.IsActive)
                return Response<bool>.Fail("User is already locked.", HttpStatusCode.BadRequest);

            user.IsActive = false;
            user.RefreshToken = null; // заблокированный пользователь не сможет обновить токен
            user.RefreshTokenExpiryTime = null;
            await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await userRepository.UpdateAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(userId));

            return Response<bool>.Success(true, "User locked successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while locking user: {UserId}", userId);
            return Response<bool>.Fail("Failed to lock user.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> UnlockUserAsync(string userId)
    {
        try
        {
            // Загружаем пользователя без графа связей (брони/отзывы), иначе UserManager не сможет его сохранить
            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

            if (user.IsActive)
                return Response<bool>.Fail("User is already active.", HttpStatusCode.BadRequest);

            user.IsActive = true;
            await userManager.SetLockoutEndDateAsync(user, null);
            await userRepository.UpdateAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(userId));

            return Response<bool>.Success(true, "User unlocked successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while unlocking user: {UserId}", userId);
            return Response<bool>.Fail("Failed to unlock user.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetUserDTO>> GetUsersAsync(UserFilter filter)
    {
        try
        {
            if (filter.CreatedFrom != null) filter.CreatedFrom = ScheduleHelper.ToUtc(filter.CreatedFrom.Value);
            if (filter.CreatedTo != null) filter.CreatedTo = ScheduleHelper.ToUtc(filter.CreatedTo.Value);

            var result = await userRepository.GetAllAsync(filter);
            var dto = await MapListWithRolesAsync(result.Data?.ToList() ?? []);
            return PagedResponse<GetUserDTO>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Users retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting filtered users");
            return PagedResponse<GetUserDTO>.Fail("Failed to retrieve users.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetUserDTO>> UploadAvatarAsync(IFormFile file)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetUserDTO>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var (extension, error) = await Infrastructure.Helpers.UploadValidator.ValidateAsync(file, Infrastructure.Helpers.UploadKind.Image);
            if (error != null)
                return Response<GetUserDTO>.Fail(error, HttpStatusCode.BadRequest);

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<GetUserDTO>.Fail("User not found.", HttpStatusCode.NotFound);

            string url;
            await using (var stream = file.OpenReadStream())
                url = await fileStorage.SaveAsync(stream, "avatars", extension!);

            var oldAvatar = user.AvatarUrl;
            user.AvatarUrl = url;
            user.UpdatedAt = DateTime.UtcNow;
            await userManager.UpdateAsync(user);
            await cache.RemoveAsync(CacheKeys.UserProfile(userId));
            await fileStorage.DeleteAsync(oldAvatar); // старый аватар больше не нужен

            var dto = await MapWithRoleAsync(user);
            return Response<GetUserDTO>.Success(dto, "Avatar uploaded successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while uploading avatar");
            return Response<GetUserDTO>.Fail("Failed to upload avatar.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ChangeMyPasswordAsync(PasswordChangeDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
                return Response<bool>.Fail("User not found.", HttpStatusCode.NotFound);

            var result = await userManager.ChangePasswordAsync(user, dto.OldPassword, dto.NewPassword);
            return result.Succeeded
                ? Response<bool>.Success(true, "Password changed successfully.")
                : Response<bool>.Fail(string.Join(", ", result.Errors.Select(e => e.Description)), HttpStatusCode.BadRequest);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while changing password");
            return Response<bool>.Fail("Failed to change password.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<UserSearchDTO>>> SearchUsersAsync(string query)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
                return Response<List<UserSearchDTO>>.Fail("Search query must be at least 2 characters.", HttpStatusCode.BadRequest);

            var users = await userRepository.SearchAsync(query.Trim(), 20);
            var currentUserId = GetCurrentUserId();
            var dto = mapper.Map<List<UserSearchDTO>>(users.Where(u => u.Id != currentUserId));
            return Response<List<UserSearchDTO>>.Success(dto, "Users found successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while searching users: {Query}", query);
            return Response<List<UserSearchDTO>>.Fail("Failed to search users.", HttpStatusCode.InternalServerError);
        }
    }
}
