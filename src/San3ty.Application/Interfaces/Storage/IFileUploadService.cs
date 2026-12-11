namespace San3ty.Application.Interfaces.Storage;

public interface IFileUploadService
{
    (bool IsValid, string? ErrorMessage) ValidateImage(string originalFileName, string contentType, long length, Stream fileStream);

    Task<(bool Success, string? RelativeUrl, string? ErrorMessage)> SaveImageAsync(
        Stream fileStream,
        string originalFileName,
        string contentType,
        long length,
        string webRootPath,
        string categoryFolder);
}
