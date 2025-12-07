using System;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.FsSrv;

internal static class _003CNcaFileSystemServiceImpl_003EF9E483907DDEEA4B1BD93CDA0465C4958249EBF3676761FBF6EBECAFBADFDDBD4__Anonymous
{
	public static Result GetDeviceHandleByMountName(out uint outHandle, U8Span name)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		if (StringUtils.GetLength(name, 8) < 8)
		{
			return ResultFs.InvalidPath.Log();
		}
		global::System.Span<byte> span = stackalloc byte[9];
		span.Clear();
		StringUtils.Copy(span, name, 8);
		uint num = default(uint);
		int num2 = default(int);
		if (!Utf8Parser.TryParse(global::System.Span<byte>.op_Implicit(span), ref num, ref num2, '\0') || num2 != 8)
		{
			return ResultFs.InvalidPath.Log();
		}
		outHandle = num;
		return Result.Success;
	}

	public static Result GetGameCardPartitionByMountName(out GameCardPartition outPartition, U8Span name)
	{
		if (StringUtils.Compare(name, CommonMountNames.GameCardFileSystemMountNameSuffixUpdate, 1) == 0)
		{
			outPartition = GameCardPartition.Update;
			return Result.Success;
		}
		if (StringUtils.Compare(name, CommonMountNames.GameCardFileSystemMountNameSuffixNormal, 1) == 0)
		{
			outPartition = GameCardPartition.Normal;
			return Result.Success;
		}
		if (StringUtils.Compare(name, CommonMountNames.GameCardFileSystemMountNameSuffixSecure, 1) == 0)
		{
			outPartition = GameCardPartition.Secure;
			return Result.Success;
		}
		outPartition = GameCardPartition.Update;
		return ResultFs.InvalidPath.Log();
	}

	public static Result GetPartitionIndex(out int outIndex, FileSystemProxyType type)
	{
		switch (type)
		{
		case FileSystemProxyType.Code:
		case FileSystemProxyType.Control:
		case FileSystemProxyType.Manual:
		case FileSystemProxyType.Meta:
		case FileSystemProxyType.Data:
			outIndex = 0;
			return Result.Success;
		case FileSystemProxyType.Rom:
		case FileSystemProxyType.RegisteredUpdate:
			outIndex = 1;
			return Result.Success;
		case FileSystemProxyType.Logo:
			outIndex = 2;
			return Result.Success;
		default:
			UnsafeHelpers.SkipParamInit<int>(out outIndex);
			return ResultFs.InvalidArgument.Log();
		}
	}

	public static void GenerateNcaDigest(out Hash outDigest, NcaReader reader1, NcaReader reader2)
	{
		UnsafeHelpers.SkipParamInit<Hash>(out outDigest);
		Sha256Generator sha256Generator = new Sha256Generator();
		sha256Generator.Initialize();
		if (reader1 != null)
		{
			RuntimeNcaHeader reference = reader1.GetHeader();
			sha256Generator.Update(SpanHelpers.AsReadOnlyByteSpan(ref reference));
		}
		if (reader2 != null)
		{
			RuntimeNcaHeader reference2 = reader2.GetHeader();
			sha256Generator.Update(SpanHelpers.AsReadOnlyByteSpan(ref reference2));
		}
		sha256Generator.GetHash(SpanHelpers.AsByteSpan(ref outDigest));
	}

	public static Result LoadNspdVerificationData(ref CodeVerificationData outCodeVerificationData, IFileSystem fileSystem)
	{
		global::System.ReadOnlySpan<byte> pathBuffer = (global::System.ReadOnlySpan<byte>)new byte[17]
		{
			47, 118, 101, 114, 105, 102, 105, 99, 97, 116,
			105, 111, 110, 68, 97, 116, 97
		};
		UniqueRef<IFile> file2 = default(UniqueRef<IFile>);
		try
		{
			Path path = new Path();
			try
			{
				Result result = PathFunctions.SetUpFixedPath(ref path.Ref(), pathBuffer);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = fileSystem.OpenFile(ref file2.Ref, ref path, OpenMode.Read);
				if (!result.IsSuccess())
				{
					if (ResultFs.PathNotFound.Includes(result))
					{
						return ResultFs.MissingNspdVerificationData.LogConverted(result);
					}
					return result.Miss();
				}
				result = ReadData(ref file2, ref outCodeVerificationData);
				if (result.IsFailure())
				{
					return ResultFs.InvalidNspdVerificationData.LogConverted(result);
				}
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)file2).Dispose();
		}
		[CompilerGenerated]
		static Result ReadData([In][RequiresLocation] ref UniqueRef<IFile> file, ref CodeVerificationData outData)
		{
			long size;
			Result size2 = file.Get.GetSize(out size);
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
			if (size != 288)
			{
				return ResultFs.InvalidNspdVerificationData.Log();
			}
			IFile get = file.Get;
			long offset = 0L;
			global::System.Span<byte> destination = SpanHelpers.AsByteSpan(ref outData);
			ReadOption option = ReadOption.None;
			long bytesRead;
			return get.Read(out bytesRead, offset, destination, in option).Ret();
		}
	}
}
