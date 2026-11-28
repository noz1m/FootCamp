using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.MeetingChats.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.MeetingChats.Repositories;

public class MeetingChatRepository(
    DataContext context,
    ILogger<MeetingChatRepository> logger) : IMeetingChatRepository
{
    public async Task<List<MeetingMessage>> GetByMatchIdAsync(Guid matchId, DateTime? before, int take)
    {
        try
        {
            var query = context.MeetingMessages
                .Include(m => m.User)
                .Where(m => m.MatchId == matchId);

            if (before != null)
                query = query.Where(m => m.CreatedAt < before);

            return await query
                .OrderByDescending(m => m.CreatedAt)
                .Take(take)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting messages for match {MatchId}", matchId);
            throw;
        }
    }

    public async Task<MeetingMessage?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.MeetingMessages
                .Include(m => m.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting message {Id}", id);
            throw;
        }
    }

    public async Task<int> CreateAsync(MeetingMessage message)
    {
        try
        {
            await context.MeetingMessages.AddAsync(message);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating message for match {MatchId}", message.MatchId);
            throw;
        }
    }

    public async Task<int> DeleteAsync(MeetingMessage message)
    {
        try
        {
            context.MeetingMessages.Remove(message);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting message {Id}", message.Id);
            throw;
        }
    }
}
