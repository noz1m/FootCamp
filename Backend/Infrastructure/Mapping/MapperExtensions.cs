using MapsterMapper;

namespace Infrastructure.Mapping;

public static class MapperExtensions
{
    // Маппинг значения, которое может быть null (результат репозитория, Data из PagedResponse):
    // null → null, без исключения. Так же вёл себя AutoMapper.
    public static TDestination? MapOrDefault<TDestination>(this IMapper mapper, object? source) =>
        source is null ? default : mapper.Map<TDestination>(source);
}
