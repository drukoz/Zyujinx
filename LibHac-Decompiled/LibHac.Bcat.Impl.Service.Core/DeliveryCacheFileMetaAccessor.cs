using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Bcat.Impl.Service.Core;

internal class DeliveryCacheFileMetaAccessor
{
	private const int MaxEntryCount = 100;

	private const int MetaFileHeaderValue = 1;

	[field: CompilerGenerated]
	private BcatServer Server
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private object Locker
	{
		[CompilerGenerated]
		get;
	} = new object();


	[field: CompilerGenerated]
	private DeliveryCacheFileMetaEntry[] Entries
	{
		[CompilerGenerated]
		get;
	} = new DeliveryCacheFileMetaEntry[100];


	[field: CompilerGenerated]
	public int Count
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public DeliveryCacheFileMetaAccessor(BcatServer server)
	{
		Server = server;
	}

	public Result ReadApplicationFileMeta(ulong applicationId, [In][RequiresLocation] ref DirectoryName directoryName, bool allowMissingMetaFile)
	{
		global::System.Span<byte> span = stackalloc byte[80];
		Server.GetStorageManager().GetFilesMetaPath(span, applicationId, ref directoryName);
		return Read(new U8Span(global::System.Span<byte>.op_Implicit(span)), allowMissingMetaFile);
	}

	public Result GetEntry(out DeliveryCacheFileMetaEntry entry, int index)
	{
		UnsafeHelpers.SkipParamInit<DeliveryCacheFileMetaEntry>(out entry);
		lock (Locker)
		{
			if (index >= Count)
			{
				return ResultBcat.NotFound.Log();
			}
			entry = Entries[index];
			return Result.Success;
		}
	}

	public Result FindEntry(out DeliveryCacheFileMetaEntry entry, [In][RequiresLocation] ref FileName fileName)
	{
		UnsafeHelpers.SkipParamInit<DeliveryCacheFileMetaEntry>(out entry);
		lock (Locker)
		{
			for (int i = 0; i < Count; i++)
			{
				if (StringUtils.CompareCaseInsensitive(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in Entries[i].Name.Value, 32), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in fileName.Value, 32)) == 0)
				{
					entry = Entries[i];
					return Result.Success;
				}
			}
			return ResultBcat.NotFound.Log();
		}
	}

	private Result Read(U8Span path, bool allowMissingMetaFile)
	{
		lock (Locker)
		{
			FileSystemClient fsClient = Server.GetFsClient();
			Result result = fsClient.OpenFile(out var handle, path, OpenMode.Read);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					if (allowMissingMetaFile)
					{
						Count = 0;
						return Result.Success;
					}
					return ResultBcat.NotFound.LogConverted(result);
				}
				return result;
			}
			try
			{
				Count = 0;
				int reference = 0;
				result = fsClient.ReadFile(out var bytesRead, handle, 0L, SpanHelpers.AsByteSpan<int>(ref reference));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (bytesRead != 4 || reference != 1)
				{
					return ResultBcat.InvalidDeliveryCacheStorageFile.Log();
				}
				global::System.Span<byte> destination = MemoryMarshal.Cast<DeliveryCacheFileMetaEntry, byte>(global::System.Span<DeliveryCacheFileMetaEntry>.op_Implicit(Entries));
				result = fsClient.ReadFile(out bytesRead, handle, 4L, destination);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				Count = (int)((long)(uint)bytesRead / (long)global::System.Runtime.CompilerServices.Unsafe.SizeOf<DeliveryCacheFileMetaEntry>());
				return Result.Success;
			}
			finally
			{
				fsClient.CloseFile(handle);
			}
		}
	}
}
