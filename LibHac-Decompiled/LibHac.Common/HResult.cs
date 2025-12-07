using LibHac.Fs;

namespace LibHac.Common;

internal static class HResult
{
	public const int ERROR_FILE_NOT_FOUND = -2147024894;

	public const int ERROR_PATH_NOT_FOUND = -2147024893;

	public const int ERROR_ACCESS_DENIED = -2147024891;

	public const int ERROR_SHARING_VIOLATION = -2147024864;

	public const int ERROR_HANDLE_EOF = -2147024858;

	public const int ERROR_HANDLE_DISK_FULL = -2147024857;

	public const int ERROR_FILE_EXISTS = -2147024816;

	public const int ERROR_DISK_FULL = -2147024784;

	public const int ERROR_INVALID_NAME = -2147024773;

	public const int ERROR_DIR_NOT_EMPTY = -2147024751;

	public const int ERROR_ALREADY_EXISTS = -2147024713;

	public const int ERROR_DIRECTORY = -2147024629;

	public const int ERROR_SPACES_NOT_ENOUGH_DRIVES = -2132344821;

	public const int COR_E_IO = -2146232800;

	public static Result HResultToHorizonResult(int hResult)
	{
		return hResult switch
		{
			-2147024894 => ResultFs.PathNotFound.Value, 
			-2147024893 => ResultFs.PathNotFound.Value, 
			-2147024891 => ResultFs.TargetLocked.Value, 
			-2147024864 => ResultFs.TargetLocked.Value, 
			-2147024858 => ResultFs.OutOfRange.Value, 
			-2147024857 => ResultFs.UsableSpaceNotEnough.Value, 
			-2147024816 => ResultFs.PathAlreadyExists.Value, 
			-2147024784 => ResultFs.UsableSpaceNotEnough.Value, 
			-2147024773 => ResultFs.PathNotFound.Value, 
			-2147024751 => ResultFs.DirectoryNotEmpty.Value, 
			-2147024713 => ResultFs.PathAlreadyExists.Value, 
			-2147024629 => ResultFs.PathNotFound.Value, 
			-2132344821 => ResultFs.UsableSpaceNotEnough.Value, 
			-2146232800 => ResultFs.TargetLocked.Value, 
			_ => ResultFs.UnexpectedInLocalFileSystemE.Value, 
		};
	}
}
