namespace Infrastructure.Storage;

// Хранилище загруженных файлов. Сейчас — локальная папка wwwroot/uploads (LocalFileStorage).
// Для S3 / Azure Blob достаточно добавить реализацию этого интерфейса и выбрать её в Storage:Provider.
public interface IFileStorage
{
    // Сохраняет файл в папку (stadiums, avatars, reviews, games) и возвращает публичный URL
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct = default);

    // Удаляет файл по URL, который вернул SaveAsync. Чужие/внешние URL игнорируются.
    Task DeleteAsync(string? url, CancellationToken ct = default);
}
