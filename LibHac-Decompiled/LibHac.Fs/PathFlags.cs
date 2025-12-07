using System;

namespace LibHac.Fs;

public struct PathFlags
{
	[Flags]
	public enum PathFormatFlags
	{
		AllowWindowsPath = 1,
		AllowRelativePath = 2,
		AllowEmptyPath = 4,
		AllowMountName = 8,
		AllowBackslash = 0x10,
		AllowInvalidCharacter = 0x20
	}

	private PathFormatFlags _formatFlags;

	public PathFlags(PathFormatFlags formatFlags)
	{
		_formatFlags = formatFlags;
	}

	public void AllowWindowsPath()
	{
		_formatFlags |= PathFormatFlags.AllowWindowsPath;
	}

	public void AllowRelativePath()
	{
		_formatFlags |= PathFormatFlags.AllowRelativePath;
	}

	public void AllowEmptyPath()
	{
		_formatFlags |= PathFormatFlags.AllowEmptyPath;
	}

	public void AllowMountName()
	{
		_formatFlags |= PathFormatFlags.AllowMountName;
	}

	public void AllowBackslash()
	{
		_formatFlags |= PathFormatFlags.AllowBackslash;
	}

	public void AllowInvalidCharacter()
	{
		_formatFlags |= PathFormatFlags.AllowInvalidCharacter;
	}

	public readonly bool IsWindowsPathAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowWindowsPath) != 0;
	}

	public readonly bool IsRelativePathAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowRelativePath) != 0;
	}

	public readonly bool IsEmptyPathAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowEmptyPath) != 0;
	}

	public readonly bool IsMountNameAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowMountName) != 0;
	}

	public readonly bool IsBackslashAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowBackslash) != 0;
	}

	public readonly bool IsInvalidCharacterAllowed()
	{
		return (_formatFlags & PathFormatFlags.AllowInvalidCharacter) != 0;
	}
}
