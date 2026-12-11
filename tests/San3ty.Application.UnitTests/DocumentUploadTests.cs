using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Mapping;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Services;
using Xunit;

namespace San3ty.Application.UnitTests;

public class DocumentUploadTests
{
    private static readonly byte[] ValidPngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    private static readonly byte[] ValidJpegHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

    [Fact]
    public async Task SaveImageAsync_ValidPng_SavesInsideUploadsDirectoryAndReturnsRelativeUrl()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"san3ty_upload_test_{Guid.NewGuid():N}");
        try
        {
            var service = new LocalFileUploadService();
            using var stream = new MemoryStream(ValidPngHeader);

            var (success, url, error) = await service.SaveImageAsync(
                stream,
                "criminal_record.png",
                "image/png",
                ValidPngHeader.Length,
                tempRoot,
                "technicians/42");

            Assert.True(success, error);
            Assert.NotNull(url);
            Assert.StartsWith("/uploads/technicians/42/", url);
            Assert.EndsWith(".png", url);

            var physicalPath = Path.Combine(tempRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(physicalPath));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public void ValidateImage_SpoofedExtensionOrInvalidMagicBytes_IsRejected()
    {
        var service = new LocalFileUploadService();
        var scriptBytes = System.Text.Encoding.UTF8.GetBytes("<script>alert(1)</script>");
        using var stream = new MemoryStream(scriptBytes);

        var (isValid, error) = service.ValidateImage("national_id.jpg", "image/jpeg", scriptBytes.Length, stream);

        Assert.False(isValid);
        Assert.NotNull(error);
    }

    [Fact]
    public void ValidateImage_DisallowedExtensionOrOversized_IsRejected()
    {
        var service = new LocalFileUploadService();
        using var svgStream = new MemoryStream(ValidPngHeader);
        var (svgValid, _) = service.ValidateImage("evil.svg", "image/svg+xml", ValidPngHeader.Length, svgStream);
        Assert.False(svgValid);

        using var bigStream = new MemoryStream(ValidJpegHeader);
        var (sizeValid, _) = service.ValidateImage("huge.jpg", "image/jpeg", 6 * 1024 * 1024, bigStream);
        Assert.False(sizeValid);
    }

    [Fact]
    public async Task TechnicianUploadDocumentAsync_CreatesUpdatesDocumentsAndResetsRejectedStatus()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"UploadDocDb_{Guid.NewGuid()}")
            .Options;
        using var context = new AppDbContext(options);
        DbSeeder.Seed(context, includeDemoData: true);

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<TechnicianMappingProfile>()).CreateMapper();
        var techService = new TechnicianService(context, mapper);

        var tech = await context.Technicians.FirstAsync();
        tech.VerificationStatus = VerificationStatus.Rejected;
        await context.SaveChangesAsync();

        var okPhoto = await techService.UploadDocumentAsync(tech.Id, DocumentType.PersonalPhoto, "/uploads/technicians/1/photo.png");
        var okId = await techService.UploadDocumentAsync(tech.Id, DocumentType.NationalId, "/uploads/technicians/1/id.jpg");
        var okCriminal = await techService.UploadDocumentAsync(tech.Id, DocumentType.CriminalRecord, "/uploads/technicians/1/criminal.jpg");

        Assert.True(okPhoto);
        Assert.True(okId);
        Assert.True(okCriminal);

        var profile = await techService.GetProfileAsync(tech.Id);
        Assert.Equal("/uploads/technicians/1/photo.png", profile.ProfilePhotoUrl);
        Assert.Contains(profile.Documents, d => d.DocumentType == DocumentType.NationalId && d.FileUrl == "/uploads/technicians/1/id.jpg");
        Assert.Contains(profile.Documents, d => d.DocumentType == DocumentType.CriminalRecord && d.FileUrl == "/uploads/technicians/1/criminal.jpg");

        var updatedTech = await context.Technicians.FirstAsync(t => t.Id == tech.Id);
        Assert.Equal(VerificationStatus.Pending, updatedTech.VerificationStatus);
    }
}
