using Domain.ApiResponse;
using Domain.DTOs.MeetingChatDTOs;

namespace Infrastructure.MeetingStreams.Interfaces;

// Трансляция встречи на Twitch/YouTube и QR-код для зрителей
public interface IMeetingStreamService
{
    Task<Response<string?>> SetStreamAsync(Guid matchId, SetStreamDTOs dto);
    Task<Response<byte[]>> GetStreamQrAsync(Guid matchId);
}
