namespace Purgo.Core.SystemInfo;

/// <summary>Free and total space on the drive Windows is installed on.</summary>
public sealed record DiskSpace(string DriveName, long FreeBytes, long TotalBytes)
{
    public static readonly DiskSpace Unknown = new("C:\\", -1, -1);

    public double FreeFraction => TotalBytes > 0 ? (double)FreeBytes / TotalBytes : 0;
}

public interface IDiskSpaceProvider
{
    DiskSpace GetSystemDrive();
}

public sealed class SystemDriveSpaceProvider : IDiskSpaceProvider
{
    public DiskSpace GetSystemDrive()
    {
        var windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var root = Path.GetPathRoot(string.IsNullOrEmpty(windowsDir) ? "C:\\" : windowsDir) ?? "C:\\";
        var drive = new DriveInfo(root);
        return new DiskSpace(drive.Name, drive.AvailableFreeSpace, drive.TotalSize);
    }
}
