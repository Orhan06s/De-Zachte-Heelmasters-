using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Validators;

namespace DeZachteHeelmeestersTests.Referrals;

[TestClass]
public class AttachmentValidatorTest
{
    private const long OneMegabyte = 1024 * 1024;

    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_PdfOfOneMegabyte_ReturnsNoErrors()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>
        {
            new("test.pdf", "application/pdf", OneMegabyte)
        };

        // Act
        var result = AttachmentValidator.Validate(attachments);

        // Assert
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_NoAttachments_ReturnsNoErrors()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>();

        // Act
        var result = AttachmentValidator.Validate(attachments);
        
        // Assert
        Assert.AreEqual(0, result.Count);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_JpgAndPng_ReturnsNoErrors()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>
        {
            new("foto.jpg", "image/jpeg", OneMegabyte),
            new("scan.png", "image/png", OneMegabyte)
        };

        // Act
        var result = AttachmentValidator.Validate(attachments);

        // Assert
        Assert.AreEqual(0, result.Count);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_WrongFileType_ReturnsFileTypeError()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>
        {
            new("virus.exe", "application/octet-stream", OneMegabyte)
        };

        // Act
        var result = AttachmentValidator.Validate(attachments);

        // Assert
        Assert.IsTrue(result.Contains(AttachmentValidator.FileTypeMessage));
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_FileLargerThanFiveMegabytes_ReturnsTooLargeError()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>
        {
            new("groot.pdf", "application/pdf", AttachmentValidator.MaxFileSize + 1)
        };

        // Act
        var result = AttachmentValidator.Validate(attachments);

        // Assert
        Assert.IsTrue(result.Contains(AttachmentValidator.TooLargeMessage));
    }

    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_FileOfExactlyFiveMegabytes_ReturnsNoErrors()
    {
        // Arrange
        var attachments = new List<AttachmentInfo>
        {
            new("precies_vijf_mb.pdf", "application/pdf", AttachmentValidator.MaxFileSize)
        };
        
        // Act
        var result = AttachmentValidator.Validate(attachments);
        
        // Assert
        Assert.AreEqual(0, result.Count);
    }
    
    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_SixAttachments_ReturnsTooManyError()
    {
        // Arrange
        var attachments = Enumerable.Range(0, 6)
            .Select(i => new AttachmentInfo($"bijlage{i}.pdf", "application/pdf", OneMegabyte))
            .ToList();

        // Act
        var result = AttachmentValidator.Validate(attachments);

        // Assert
        Assert.IsTrue(result.Contains(AttachmentValidator.TooManyMessage));
    }

    [TestMethod]
    [TestProperty("VWZ-01", "Bijlage")]
    public void TC_VWZ_02_Validate_FiveAttachments_ReturnsNoErrors()
    {
        // Arrange
        var attachments = Enumerable.Range(0, 5)
            .Select(i => new AttachmentInfo($"bijlage{i}.pdf", "application/pdf", OneMegabyte))
            .ToList();

        // Act
        var result = AttachmentValidator.Validate(attachments);
        
        // Assert
        Assert.AreEqual(0, result.Count);
    }
}