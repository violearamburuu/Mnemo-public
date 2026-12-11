namespace Mnemo.Web.Importing;

public sealed record UploadLimits(
    long MaxFileBytes = 20 * UploadLimits.Megabyte,
    long MaxZipBytes = 200 * UploadLimits.Megabyte,
    long MaxExtractedBytes = 500 * UploadLimits.Megabyte,
    int MaxZipEntries = 5000,
    int MaxFilesPerUpload = 50)
{
    public const long Megabyte = 1024 * 1024;

    public long MaxBytesFor(string fileName) =>
        UploadFileTypes.ExtensionOf(fileName) == UploadFileTypes.Zip ? MaxZipBytes : MaxFileBytes;
}
