namespace EvilBrains.EvilStock.Business.ImportRuns;

/// <summary>
/// Whether the account of an upload exists and is of the upload's platform.
/// </summary>
internal enum UploadAccount
{
    Found,

    NotFound,

    OtherPlatform,
}
