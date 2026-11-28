namespace ApiDemo.Services;

public interface IFileService
{
    Task<string> UploadLeaveAttachmentAsync(IFormFile file);
}
