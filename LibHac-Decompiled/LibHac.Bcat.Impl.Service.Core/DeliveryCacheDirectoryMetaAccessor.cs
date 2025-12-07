using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Bcat.Impl.Service.Core;

internal class DeliveryCacheDirectoryMetaAccessor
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
	private DeliveryCacheDirectoryMetaEntry[] Entries
	{
		[CompilerGenerated]
		get;
	} = new DeliveryCacheDirectoryMetaEntry[100];


	[field: CompilerGenerated]
	public int Count
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public DeliveryCacheDirectoryMetaAccessor(BcatServer server)
	{
		Server = server;
	}

	public Result ReadApplicationDirectoryMeta(ulong applicationId, bool allowMissingMetaFile)
	{
		global::System.Span<byte> span = stackalloc byte[80];
		Server.GetStorageManager().GetDirectoriesMetaPath(span, applicationId);
		return Read(new U8Span(global::System.Span<byte>.op_Implicit(span)), allowMissingMetaFile);
	}

	public Result GetEntry(out DeliveryCacheDirectoryMetaEntry entry, int index)
	{
		UnsafeHelpers.SkipParamInit<DeliveryCacheDirectoryMetaEntry>(out entry);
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
				global::System.Span<byte> destination = MemoryMarshal.Cast<DeliveryCacheDirectoryMetaEntry, byte>(global::System.Span<DeliveryCacheDirectoryMetaEntry>.op_Implicit(Entries));
				result = fsClient.ReadFile(out bytesRead, handle, 4L, destination);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				Count = (int)((long)(uint)bytesRead / (long)global::System.Runtime.CompilerServices.Unsafe.SizeOf<DeliveryCacheDirectoryMetaEntry>());
				return Result.Success;
			}
			finally
			{
				fsClient.CloseFile(handle);
			}
		}
	}
}
