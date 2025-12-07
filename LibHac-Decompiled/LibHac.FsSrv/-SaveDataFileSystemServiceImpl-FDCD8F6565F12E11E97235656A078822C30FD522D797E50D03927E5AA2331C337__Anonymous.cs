using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.FsSrv;

internal static class _003CSaveDataFileSystemServiceImpl_003EFDCD8F6565F12E11E97235656A078822C30FD522D797E50D03927E5AA2331C337__Anonymous
{
	public static bool IsDeviceUniqueMac(SaveDataSpaceId spaceId)
	{
		if (spaceId != 0 && spaceId != SaveDataSpaceId.User && spaceId != SaveDataSpaceId.Temporary && spaceId != SaveDataSpaceId.ProperSystem)
		{
			return spaceId == SaveDataSpaceId.SafeMode;
		}
		return true;
	}

	public static Result WipeData(IFileSystem fileSystem, [In][RequiresLocation] ref Path filePath, RandomDataGenerator generateKey)
	{
		Result result = Result.Success;
		using (UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>))
		{
			Result result2 = fileSystem.OpenFile(ref uniqueRef.Ref, ref filePath, OpenMode.ReadWrite);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			try
			{
				result2 = uniqueRef.Get.GetSize(out var size);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				global::System.Span<byte> span = stackalloc byte[16];
				global::System.Span<byte> span2 = stackalloc byte[16];
				generateKey(span);
				using PooledBuffer pooledBuffer = default(PooledBuffer);
				pooledBuffer.AllocateParticularlyLarge(4194304, 4096);
				global::System.Span<byte> buffer = pooledBuffer.GetBuffer();
				buffer.Clear();
				span2.Clear();
				long num = 0L;
				while (size > 0)
				{
					int num2 = (int)Math.Min(size, (long)buffer.Length);
					int num3 = Alignment.AlignUp<int>(num2, 16uL);
					Aes.EncryptCtr128(global::System.Span<byte>.op_Implicit(buffer.Slice(0, num3)), buffer.Slice(0, num2), global::System.Span<byte>.op_Implicit(span), global::System.Span<byte>.op_Implicit(span2));
					IFile get = uniqueRef.Get;
					long offset = num;
					global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(buffer.Slice(0, num2));
					WriteOption option = WriteOption.None;
					Result result3 = get.Write(offset, source, in option);
					if (result.IsSuccess() && result3.IsFailure())
					{
						result = result3;
					}
					LibHac.FsSystem.Utility.AddCounter(span2, (ulong)BitUtil.DivideUp<int>(num2, 16));
					num += num2;
					size -= num2;
				}
			}
			finally
			{
				uniqueRef.Get.Flush().IgnoreResult();
			}
		}
		if (result.IsSuccess())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
