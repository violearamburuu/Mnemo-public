namespace Mnemo.Web.Importing;

public enum UploadRejection
{
    InvalidSubjectName,
    InvalidFileName,
    UnsupportedFormat,
    ContentMismatch,
    TooLarge,
    InvalidZip,
    UnsafeZipPath,
}

public sealed class UploadRejectedException(UploadRejection reason, string fileName)
    : Exception($"Upload rejected ({reason}): {fileName}")
{
    public UploadRejection Reason { get; } = reason;

    public string FileName { get; } = fileName;
}
