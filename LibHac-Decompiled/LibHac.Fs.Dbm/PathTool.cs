using System;
using System.Runtime.CompilerServices;

namespace LibHac.Fs.Dbm;

public class PathTool
{
	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	public ref struct PathParser
	{
		private ref byte _previousStartPath;

		private ref byte _previousEndPath;

		private ref byte _nextPath;

		private bool _isParseFinished;

		public PathParser()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(global::System.ReadOnlySpan<byte> fullPath)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result FinalizeObject()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly bool IsParseFinished()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly bool IsDirectoryPath()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result GetNextDirectoryName(ref DirectoryName outDirectoryName, out ulong outDirectoryNameLength)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly Result GetAsDirectoryName(ref DirectoryName outName, out ulong outNameLength)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly Result GetAsFileName(ref FileName outName, out ulong outNameLength)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public static bool IsSeparator(byte c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsCurrentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsParentDirectory(global::System.ReadOnlySpan<byte> path)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsCurrentDirectory(in DirectoryName name, ulong length)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsParentDirectory(in DirectoryName name, ulong length)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsEqualDirectoryName(in DirectoryName directoryName1, in DirectoryName directoryName2)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsEqualFileName(in FileName fileName1, in FileName fileName2)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static ulong GetDirectoryNameLength(in DirectoryName name)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool GetDirectoryName(ref DirectoryName outName, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static ulong GetFileNameLength(in FileName name)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool GetFileName(ref FileName outName, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool ConvertDirectoryNameToFileName(ref FileName outFileName, in DirectoryName directoryName)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool ConvertFileNameToDirectoryName(ref DirectoryName outDirectoryName, in FileName fileName)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
