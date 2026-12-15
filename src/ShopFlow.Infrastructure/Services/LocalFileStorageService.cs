using ShopFlow.Application.Abstractions.Services;

namespace ShopFlow.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

    public async Task<string> UploadAsync(
        Stream fileStream,
        string fileName,
        string folder,
        CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var safeFolder = folder.Trim('/', '\\').Replace("..", string.Empty);
        var uploadDirectory = Path.Combine(_webRootPath, "uploads", safeFolder);

        Directory.CreateDirectory(uploadDirectory);

        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(uploadDirectory, uniqueFileName);

        await using var destination = new FileStream(physicalPath, FileMode.Create);
        await fileStream.CopyToAsync(destination, cancellationToken);

        return $"/uploads/{safeFolder}/{uniqueFileName}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl) || !fileUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

        var relativePath = fileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var physicalPath = Path.GetFullPath(Path.Combine(_webRootPath, relativePath));
        var uploadsRoot = Path.GetFullPath(Path.Combine(_webRootPath, "uploads"));

        // Path Traversal güvenlik kontrolü
        if (physicalPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }

        return Task.CompletedTask;
    }
}