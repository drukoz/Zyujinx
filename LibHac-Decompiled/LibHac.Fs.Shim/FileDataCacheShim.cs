using System;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for configuring the global file data cache.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class FileDataCacheShim
{
	internal struct Globals : global::System.IDisposable
	{
		public global::System.IntPtr FileSystemProxyServiceObjectInitGuard;

		public GlobalFileDataCacheAccessorHolder GlobalFileDataCacheAccessorHolder;

		public void Dispose()
		{
			GlobalFileDataCacheAccessorHolder.Dispose();
		}
	}

	internal class GlobalFileDataCacheAccessorHolder
	{
		private FileDataCacheAccessor _accessor;

		private ReaderWriterLock _accessorLock;

		private long _cacheSize;

		private bool _isDefault;

		public GlobalFileDataCacheAccessorHolder(HorizonClient hos)
		{
			_accessorLock = new ReaderWriterLock(hos.Os);
		}

		public void Dispose()
		{
			_accessorLock?.Dispose();
		}

		public ReaderWriterLock GetLock()
		{
			return _accessorLock;
		}

		public bool HasAccessor()
		{
			return _accessor != null;
		}

		public void SetAccessor()
		{
			_accessor = null;
		}

		public void SetAccessor(FileDataCacheAccessor accessor, long cacheSize, bool isDefault)
		{
			_accessor = accessor;
			_cacheSize = cacheSize;
			_isDefault = isDefault;
		}

		public FileDataCacheAccessor GetAccessor()
		{
			return _accessor;
		}

		public long GetCacheSize()
		{
			return _cacheSize;
		}

		public bool IsDefaultGlobalFileDataCache()
		{
			return _isDefault;
		}
	}

	private static GlobalFileDataCacheAccessorHolder GetGlobalFileDataCacheAccessorHolder(FileSystemClient fs)
	{
		ref Globals fileDataCache = ref fs.Globals.FileDataCache;
		using InitializationGuard initializationGuard = new InitializationGuard(ref fileDataCache.FileSystemProxyServiceObjectInitGuard, fs.Globals.InitMutex);
		if (!initializationGuard.IsInitialized)
		{
			fileDataCache.GlobalFileDataCacheAccessorHolder = new GlobalFileDataCacheAccessorHolder(fs.Hos);
		}
		return fileDataCache.GlobalFileDataCacheAccessorHolder;
	}

	private static Result EnableGlobalFileDataCacheImpl(FileSystemClient fs, global::System.Memory<byte> buffer, bool isDefault)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result DisableGlobalFileDataCacheImpl(FileSystemClient fs)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static int PrintDefaultGlobalFileDataCacheAccessLog(global::System.Span<byte> textBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static bool IsGlobalFileDataCacheEnabled(this FileSystemClientImpl fs)
	{
		return false;
	}

	internal static bool TryGetGlobalFileDataCacheAccessor(this FileSystemClientImpl fs, ref GlobalFileDataCacheAccessorReadableScopedPointer scopedPointer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	internal static void SetGlobalFileDataCacheAccessorForDebug(this FileSystemClientImpl fs, FileDataCacheAccessor accessor)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void EnableGlobalFileDataCache(this FileSystemClient fs, global::System.Memory<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void DisableGlobalFileDataCache(this FileSystemClient fs)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void EnableDefaultGlobalFileDataCache(this FileSystemClient fs, global::System.Memory<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsDefaultGlobalFileDataCacheEnabled(this FileSystemClient fs)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
