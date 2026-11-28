using Domain.ApiResponse;
using Domain.DTOs.ComputerClubDTOs;
using Domain.Filter;

namespace Infrastructure.ComputerClubs.Interfaces;

// Компьютерный клуб хранится в таблице Stadiums (VenueType = computer_club) + ComputerClubSpecs,
// поэтому сервис работает через IStadiumRepository
public interface IComputerClubService
{
    Task<PagedResponse<GetComputerClubDTOs>> GetClubsAsync(StadiumFilter filter);
    Task<Response<GetComputerClubDTOs>> GetClubByIdAsync(Guid id);
    Task<Response<GetComputerClubDTOs>> CreateClubAsync(CreateComputerClubDTOs dto);
    Task<Response<GetComputerClubDTOs>> UpdateClubAsync(Guid id, UpdateComputerClubDTOs dto);
    Task<Response<bool>> DeleteClubAsync(Guid id);
}
