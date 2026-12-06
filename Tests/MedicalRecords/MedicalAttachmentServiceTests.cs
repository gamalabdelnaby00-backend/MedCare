using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.MedicalRecords.Services;
using MedCare.Domain.MedicalRecords;
using Moq;

namespace Tests.MedicalRecords;

public class MedicalAttachmentServiceTests
{
    [Fact]
    public async Task UploadAsync_ShouldRejectUnsupportedExtension()
    {
        var service = CreateService(out _, out _, out _, out _);
        await using var stream = new MemoryStream([1, 2, 3]);
        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadAsync(Guid.NewGuid(), stream,
            "payload.exe", "application/octet-stream", 3, null));
    }

    [Fact]
    public async Task UploadAsync_ShouldRejectFilesOver15Mb()
    {
        var service = CreateService(out _, out _, out _, out _);
        await using var stream = new MemoryStream([1]);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UploadAsync(Guid.NewGuid(), stream,
            "scan.pdf", "application/pdf", 15 * 1024 * 1024 + 1, null));
    }

    [Fact]
    public async Task UploadAsync_ShouldRejectUnknownVisit()
    {
        var service = CreateService(out _, out var visits, out _, out _);
        visits.Setup(x => x.GetVisitByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((MedicalVisit?)null);
        await using var stream = new MemoryStream([1]);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UploadAsync(Guid.NewGuid(), stream,
            "scan.pdf", "application/pdf", 1, null));
    }

    [Fact]
    public async Task UploadAsync_ShouldPersistAttachmentAndSaveChanges()
    {
        var service = CreateService(out var repository, out var visits, out var storage, out var unitOfWork);
        visits.Setup(x => x.GetVisitByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new MedicalVisit());
        storage.Setup(x => x.SaveAsync(It.IsAny<Stream>(), ".pdf", It.IsAny<CancellationToken>())).ReturnsAsync("2026/11/test.pdf");
        byte[] pdfHeader = System.Text.Encoding.ASCII.GetBytes("%PDF-1.7");
        await using var stream = new MemoryStream(pdfHeader);
        var result = await service.UploadAsync(Guid.NewGuid(), stream, "report.pdf", "application/pdf", pdfHeader.Length, "Report");
        Assert.Equal("report.pdf", result.FileName);
        repository.Verify(x => x.AddAsync(It.Is<MedicalAttachment>(a => a.StorageKey == "2026/11/test.pdf"), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }


    [Fact]
    public async Task UploadAsync_ShouldRejectSpoofedPdfSignature()
    {
        var service = CreateService(out _, out var visits, out _, out _);
        visits.Setup(x => x.GetVisitByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MedicalVisit());
        await using var stream = new MemoryStream(System.Text.Encoding.ASCII.GetBytes("not a pdf"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadAsync(Guid.NewGuid(), stream,
            "report.pdf", "application/pdf", 9, null));
    }

    private static MedicalAttachmentService CreateService(out Mock<IMedicalAttachmentRepository> repository,
        out Mock<IMedicalRecordRepository> visits, out Mock<IMedicalFileStorage> storage, out Mock<IUnitOfWork> unitOfWork)
    {
        repository = new Mock<IMedicalAttachmentRepository>();
        visits = new Mock<IMedicalRecordRepository>();
        storage = new Mock<IMedicalFileStorage>();
        unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return new MedicalAttachmentService(repository.Object, visits.Object, storage.Object, unitOfWork.Object);
    }
}
