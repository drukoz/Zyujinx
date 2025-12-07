using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.Ncm;

namespace LibHac.Bcat.Impl.Service.Core;

internal class DeliveryCacheStorageManager
{
	private struct Entry
	{
		[field: CompilerGenerated]
		public ulong ApplicationId
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public long RefCount
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}
	}

	private const int MaxEntryCount = 4;

	private readonly object _locker = new object();

	[field: CompilerGenerated]
	private BcatServer Server
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private Entry[] Entries
	{
		[CompilerGenerated]
		get;
	} = new Entry[4];


	[field: CompilerGenerated]
	private bool DisableStorage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>"<c>bcat-dc-</c>"</summary>
	private static global::System.ReadOnlySpan<byte> DeliveryCacheMountNamePrefix => (global::System.ReadOnlySpan<byte>)new byte[8] { 98, 99, 97, 116, 45, 100, 99, 45 };

	/// <summary>"<c>:/</c>"</summary>
	private static global::System.ReadOnlySpan<byte> RootPath => (global::System.ReadOnlySpan<byte>)new byte[2] { 58, 47 };

	/// <summary>"<c>:/passphrase.bin</c>"</summary>
	private static global::System.ReadOnlySpan<byte> PassphrasePath => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		58, 47, 112, 97, 115, 115, 112, 104, 114, 97,
		115, 101, 46, 98, 105, 110
	};

	/// <summary>"<c>:/list.msgpack</c>"</summary>
	private static global::System.ReadOnlySpan<byte> DeliveryListPath => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		58, 47, 108, 105, 115, 116, 46, 109, 115, 103,
		112, 97, 99, 107
	};

	/// <summary>"<c>:/etag.bin</c>"</summary>
	private static global::System.ReadOnlySpan<byte> EtagPath => (global::System.ReadOnlySpan<byte>)new byte[10] { 58, 47, 101, 116, 97, 103, 46, 98, 105, 110 };

	/// <summary>"<c>:/na_required</c>"</summary>
	private static global::System.ReadOnlySpan<byte> NaRequiredPath => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		58, 47, 110, 97, 95, 114, 101, 113, 117, 105,
		114, 101, 100
	};

	/// <summary>"<c>:/index.lock</c>"</summary>
	private static global::System.ReadOnlySpan<byte> IndexLockPath => (global::System.ReadOnlySpan<byte>)new byte[12]
	{
		58, 47, 105, 110, 100, 101, 120, 46, 108, 111,
		99, 107
	};

	/// <summary>"<c>:/directories</c>"</summary>
	private static global::System.ReadOnlySpan<byte> DirectoriesPath => (global::System.ReadOnlySpan<byte>)new byte[13]
	{
		58, 47, 100, 105, 114, 101, 99, 116, 111, 114,
		105, 101, 115
	};

	/// <summary>"<c>files.meta</c>"</summary>
	private static global::System.ReadOnlySpan<byte> FilesMetaFileName => (global::System.ReadOnlySpan<byte>)new byte[10] { 102, 105, 108, 101, 115, 46, 109, 101, 116, 97 };

	/// <summary>"<c>:/directories.meta</c>"</summary>
	private static global::System.ReadOnlySpan<byte> DirectoriesMetaPath => (global::System.ReadOnlySpan<byte>)new byte[18]
	{
		58, 47, 100, 105, 114, 101, 99, 116, 111, 114,
		105, 101, 115, 46, 109, 101, 116, 97
	};

	/// <summary>"<c>files</c>"</summary>
	private static global::System.ReadOnlySpan<byte> FilesDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[5] { 102, 105, 108, 101, 115 };

	public DeliveryCacheStorageManager(BcatServer server)
	{
		Server = server;
		DisableStorage = false;
	}

	public Result Open(ulong applicationId)
	{
		lock (_locker)
		{
			Result result = FindOrGetUnusedEntry(out var entryIndex, applicationId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			ref Entry reference = ref Entries[entryIndex];
			if (reference.RefCount != 0L)
			{
				return ResultBcat.TargetLocked.Log();
			}
			MountName mountName = default(MountName);
			U8StringBuilder sb = new U8StringBuilder(mountName.Name);
			_ = ref sb.Append(DeliveryCacheMountNamePrefix).AppendFormat(entryIndex, 'd', 2);
			if (!DisableStorage)
			{
				result = Server.GetFsClient().MountBcatSaveData(new U8Span(global::System.Span<byte>.op_Implicit(mountName.Name)), new LibHac.Ncm.ApplicationId(applicationId));
				if (result.IsFailure())
				{
					if (ResultFs.TargetNotFound.Includes(result))
					{
						return ResultBcat.SaveDataNotFound.LogConverted(result);
					}
					return result;
				}
			}
			reference.ApplicationId = applicationId;
			reference.RefCount++;
			return Result.Success;
		}
	}

	public void Release(ulong applicationId)
	{
		lock (_locker)
		{
			int num = FindEntry(applicationId);
			ref Entry reference = ref Entries[num];
			reference.RefCount--;
			if (reference.RefCount == 0L)
			{
				MountName mountName = default(MountName);
				U8StringBuilder sb = new U8StringBuilder(mountName.Name);
				_ = ref sb.Append(DeliveryCacheMountNamePrefix).AppendFormat(num, 'd', 2);
				if (!DisableStorage)
				{
					Server.GetFsClient().Unmount(new U8Span(global::System.Span<byte>.op_Implicit(mountName.Name)));
				}
				reference.ApplicationId = 0uL;
			}
		}
	}

	public void Commit(ulong applicationId)
	{
		lock (_locker)
		{
			int value = FindEntry(applicationId);
			MountName mountName = default(MountName);
			U8StringBuilder sb = new U8StringBuilder(mountName.Name);
			_ = ref sb.Append(DeliveryCacheMountNamePrefix).AppendFormat(value, 'd', 2);
			if (!DisableStorage)
			{
				Result result = Server.GetFsClient().Commit(new U8Span(global::System.Span<byte>.op_Implicit(mountName.Name)));
				if (result.IsFailure())
				{
					throw new HorizonResultException(result, "Abort");
				}
			}
		}
	}

	public Result GetFreeSpaceSize(out long size, ulong applicationId)
	{
		lock (_locker)
		{
			global::System.Span<byte> span = stackalloc byte[32];
			U8StringBuilder sb = new U8StringBuilder(span);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(RootPath);
			if (DisableStorage)
			{
				size = 71303168L;
				return Result.Success;
			}
			return Server.GetFsClient().GetFreeSpaceSize(out size, new U8Span(global::System.Span<byte>.op_Implicit(span)));
		}
	}

	public void GetPassphrasePath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(PassphrasePath);
		}
	}

	public void GetDeliveryListPath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DeliveryListPath);
		}
	}

	public void GetEtagFilePath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(EtagPath);
		}
	}

	public void GetNaRequiredPath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(NaRequiredPath);
		}
	}

	public void GetIndexLockPath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(IndexLockPath);
		}
	}

	public void GetFilePath(global::System.Span<byte> pathBuffer, ulong applicationId, [In][RequiresLocation] ref DirectoryName directoryName, [In][RequiresLocation] ref FileName fileName)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DirectoriesPath).Append(47).Append(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in directoryName.Value, 32))
				.Append(47)
				.Append(FilesDirectoryName)
				.Append(47)
				.Append(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in fileName.Value, 32));
		}
	}

	public void GetFilesMetaPath(global::System.Span<byte> pathBuffer, ulong applicationId, [In][RequiresLocation] ref DirectoryName directoryName)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DirectoriesPath).Append(47).Append(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in directoryName.Value, 32))
				.Append(47)
				.Append(FilesMetaFileName);
		}
	}

	public void GetDirectoriesPath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DirectoriesPath);
		}
	}

	public void GetDirectoryPath(global::System.Span<byte> pathBuffer, ulong applicationId, [In][RequiresLocation] ref DirectoryName directoryName)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DirectoriesPath).Append(47).Append(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in directoryName.Value, 32));
		}
	}

	public void GetDirectoriesMetaPath(global::System.Span<byte> pathBuffer, ulong applicationId)
	{
		lock (_locker)
		{
			U8StringBuilder sb = new U8StringBuilder(pathBuffer);
			AppendMountName(ref sb, applicationId);
			_ = ref sb.Append(DirectoriesMetaPath);
		}
	}

	private void AppendMountName(ref U8StringBuilder sb, ulong applicationId)
	{
		int value = FindEntry(applicationId);
		_ = ref sb.Append(DeliveryCacheMountNamePrefix).AppendFormat(value, 'd', 2);
	}

	private Result FindOrGetUnusedEntry(out int entryIndex, ulong applicationId)
	{
		UnsafeHelpers.SkipParamInit<int>(out entryIndex);
		for (int i = 0; i < Entries.Length; i++)
		{
			if (Entries[i].ApplicationId == applicationId)
			{
				entryIndex = i;
				return Result.Success;
			}
		}
		for (int j = 0; j < Entries.Length; j++)
		{
			if (Entries[j].ApplicationId == 0L)
			{
				entryIndex = j;
				return Result.Success;
			}
		}
		return ResultBcat.StorageOpenLimitReached.Log();
	}

	private int FindEntry(ulong applicationId)
	{
		Entry[] entries = Entries;
		for (int i = 0; i < entries.Length; i++)
		{
			if (entries[i].ApplicationId == applicationId)
			{
				return i;
			}
		}
		return 1;
	}
}
