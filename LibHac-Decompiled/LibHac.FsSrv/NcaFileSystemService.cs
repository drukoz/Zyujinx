using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Lr;
using LibHac.Ncm;
using LibHac.Sf;
using LibHac.Spl;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Handles NCA-related calls for <see cref="T:LibHac.FsSrv.FileSystemProxyImpl" />.
/// </summary>
/// <remarks>FS will have one instance of this class for every connected process.
/// The FS permissions of the calling process are checked on every function call.
/// <br />Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
internal class NcaFileSystemService : IRomFileSystemAccessFailureManager, global::System.IDisposable
{
	private const int AocSemaphoreCount = 128;

	private const int RomSemaphoreCount = 10;

	private const int RomDivisionSizeUnitCountSemaphoreCount = 128;

	private WeakRef<NcaFileSystemService> _selfReference;

	private readonly NcaFileSystemServiceImpl _serviceImpl;

	private ulong _processId;

	private SemaphoreAdapter _aocMountCountSemaphore;

	private SemaphoreAdapter _romMountCountSemaphore;

	private SemaphoreAdapter _romDivisionSizeUnitCountSemaphore;

	private NcaFileSystemService(NcaFileSystemServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
		_aocMountCountSemaphore = new SemaphoreAdapter(128, 128);
		_romMountCountSemaphore = new SemaphoreAdapter(10, 10);
		_romDivisionSizeUnitCountSemaphore = new SemaphoreAdapter(128, 128);
	}

	private SharedRef<NcaFileSystemService> GetSharedFromThis()
	{
		return SharedRef<NcaFileSystemService>.Create(ref _selfReference);
	}

	private SharedRef<IRomFileSystemAccessFailureManager> GetSharedAccessFailureManagerFromThis()
	{
		return SharedRef<IRomFileSystemAccessFailureManager>.Create(ref _selfReference);
	}

	public static SharedRef<NcaFileSystemService> CreateShared(NcaFileSystemServiceImpl serviceImpl, ulong processId)
	{
		NcaFileSystemService ncaFileSystemService = new NcaFileSystemService(serviceImpl, processId);
		SharedRef<NcaFileSystemService> other = new SharedRef<NcaFileSystemService>(ncaFileSystemService);
		try
		{
			ncaFileSystemService._selfReference.Set(ref other);
			return SharedRef<NcaFileSystemService>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		_aocMountCountSemaphore?.Dispose();
		_romMountCountSemaphore?.Dispose();
		_romDivisionSizeUnitCountSemaphore?.Dispose();
		_selfReference.Destroy();
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return new ProgramRegistryImpl(_serviceImpl.FsServer).GetProgramInfo(out programInfo, _processId).Ret();
	}

	private Result GetProgramInfoByProcessId(out ProgramInfo programInfo, ulong processId)
	{
		return new ProgramRegistryImpl(_serviceImpl.FsServer).GetProgramInfo(out programInfo, processId).Ret();
	}

	private Result GetProgramInfoByProgramId(out ProgramInfo programInfo, ulong programId)
	{
		return new ProgramRegistryImpl(_serviceImpl.FsServer).GetProgramInfoByProgramId(out programInfo, programId).Ret();
	}

	public Result OpenFileSystemWithPatch(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ProgramId programId, FileSystemProxyType type)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			switch (type)
			{
			case FileSystemProxyType.Manual:
			{
				if (!programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountContentManual).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				programInfo2 = GetProgramInfoByProgramId(out var programInfo3, programId.Value);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				LibHac.Fs.Path path = new LibHac.Fs.Path();
				try
				{
					bool outIsDirectory;
					ContentAttributes outContentAttributes;
					ulong outOriginalProgramId;
					Result result = _serviceImpl.ResolveApplicationHtmlDocumentPath(out outIsDirectory, ref path.Ref(), out outContentAttributes, out outOriginalProgramId, programId.Value, programInfo3.StorageId);
					if (result.IsFailure() && !ResultLr.HtmlDocumentNotFound.Includes(result))
					{
						return result.Miss();
					}
					LibHac.Fs.Path path2 = new LibHac.Fs.Path();
					try
					{
						ContentAttributes outContentAttributes2;
						Result result2 = _serviceImpl.ResolveRegisteredHtmlDocumentPath(ref path2.Ref(), out outContentAttributes2, programId.Value);
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
						try
						{
							if (ResultLr.HtmlDocumentNotFound.Includes(result2))
							{
								if (result.IsFailure())
								{
									return result.Miss();
								}
								programInfo2 = _serviceImpl.OpenFileSystem(ref baseFileSystem.Ref, ref path, outContentAttributes, type, programId.Value, outIsDirectory);
								if (programInfo2.IsFailure())
								{
									return programInfo2.Miss();
								}
							}
							else
							{
								if (result2.IsFailure())
								{
									return result2.Miss();
								}
								ref LibHac.Fs.Path originalNcaPath = ref result.IsSuccess() ? ref path : ref PathExtensions.GetNullRef();
								programInfo2 = _serviceImpl.OpenFileSystemWithPatch(ref baseFileSystem.Ref, ref originalNcaPath, outContentAttributes, ref path2, outContentAttributes2, type, outOriginalProgramId, programId.Value);
								if (programInfo2.IsFailure())
								{
									return programInfo2.Miss();
								}
							}
							SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.All));
							try
							{
								SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
								try
								{
									SharedRef<IRomFileSystemAccessFailureManager> accessFailureManager = SharedRef<IRomFileSystemAccessFailureManager>.Create(ref _selfReference);
									try
									{
										SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem4 = DeepRetryFileSystem.CreateShared(ref baseFileSystem3, ref accessFailureManager);
										try
										{
											using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem4, allowAllOperations: false);
											outFileSystem.SetByMove(ref sharedRef.Ref);
											return Result.Success;
										}
										finally
										{
											((global::System.IDisposable)baseFileSystem4).Dispose();
										}
									}
									finally
									{
										((global::System.IDisposable)accessFailureManager).Dispose();
									}
								}
								finally
								{
									((global::System.IDisposable)baseFileSystem3).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)baseFileSystem2).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem).Dispose();
						}
					}
					finally
					{
						path2.Dispose();
					}
				}
				finally
				{
					path.Dispose();
				}
			}
			case FileSystemProxyType.Logo:
			case FileSystemProxyType.Control:
			case FileSystemProxyType.Meta:
			case FileSystemProxyType.Data:
			case FileSystemProxyType.Package:
				return ResultFs.NotImplemented.Log();
			default:
				return ResultFs.InvalidArgument.Log();
			}
		}
	}

	public Result OpenCodeFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, OutBuffer outVerificationData, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ProgramId programId)
	{
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(programId.Value);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			if (!_serviceImpl.FsServer.IsInitialProgram(_processId))
			{
				return ResultFs.PermissionDenied.Log();
			}
			bool isDirectory = PathUtility.IsDirectoryPath(ref path);
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				Result result = path2.InitializeWithReplaceUnc(path.Str);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowMountName();
				flags.AllowWindowsPath();
				result = path2.Normalize(flags);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (outVerificationData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<CodeVerificationData>())
				{
					return ResultFs.InvalidArgument.Log();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					result = _serviceImpl.OpenFileSystem(ref baseFileSystem.Ref, ref outVerificationData.As<CodeVerificationData>(), ref path2, attributes, FileSystemProxyType.Code, canMountSystemDataPrivate: false, programId.Value, isDirectory);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
						try
						{
							using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem3).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				path2.Dispose();
			}
		}
	}

	public Result OpenDataFileSystemByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfo2 = OpenDataFileSystemCore(ref baseFileSystem.Ref, out var isHostFs, programInfo.ProgramId.Value, programInfo.StorageId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				if (isHostFs)
				{
					baseFileSystem2.SetByMove(ref baseFileSystem.Ref);
				}
				else
				{
					baseFileSystem2.Reset(new AsynchronousAccessFileSystem(ref baseFileSystem));
				}
				using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem2, allowAllOperations: false);
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	private Result TryAcquireAddOnContentDivisionSizeUnitCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphore, LibHac.Fs.IStorage storage)
	{
		Result size2 = storage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		int count = (int)BitUtil.DivideUp<long>(size, _serviceImpl.GetAddOnContentDivisionSize());
		SharedRef<NcaFileSystemService> objectToPin = GetSharedFromThis();
		try
		{
			size2 = LibHac.FsSystem.Utility.MakeUniqueLockWithPin(ref outSemaphore, _aocMountCountSemaphore, count, ref objectToPin);
			if (!size2.IsSuccess())
			{
				if (ResultFs.OpenCountLimit.Includes(size2))
				{
					return ResultFs.AocMountDivisionSizeUnitCountLimit.LogConverted(size2);
				}
				return size2.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)objectToPin).Dispose();
		}
	}

	private Result TryAcquireRomMountCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphore)
	{
		using SharedRef<NcaFileSystemService> sharedRef = GetSharedFromThis();
		Result result = LibHac.FsSystem.Utility.MakeUniqueLockWithPin(ref outSemaphore, _romMountCountSemaphore, ref sharedRef.Ref);
		if (!result.IsSuccess())
		{
			if (ResultFs.OpenCountLimit.Includes(result))
			{
				return ResultFs.RomMountCountLimit.LogConverted(result);
			}
			return result.Miss();
		}
		return Result.Success;
	}

	private Result TryAcquireRomDivisionSizeUnitCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphore, ref UniqueRef<IUniqueLock> mountCountSemaphore, LibHac.Fs.IStorage storage)
	{
		Result size2 = storage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		int count = (int)BitUtil.DivideUp<long>(size, _serviceImpl.GetRomDivisionSize());
		SharedRef<NcaFileSystemService> objectToPin = GetSharedFromThis();
		try
		{
			size2 = LibHac.FsSystem.Utility.MakeUniqueLockWithPin(ref outSemaphore, ref mountCountSemaphore, _romDivisionSizeUnitCountSemaphore, count, ref objectToPin);
			if (!size2.IsSuccess())
			{
				if (ResultFs.OpenCountLimit.Includes(size2))
				{
					return ResultFs.RomMountDivisionSizeUnitCountLimit.LogConverted(size2);
				}
				return size2.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)objectToPin).Dispose();
		}
	}

	public void IncrementRomFsDeepRetryStartCount()
	{
		_serviceImpl.IncrementRomFsDeepRetryStartCount();
	}

	public void IncrementRomFsRemountForDataCorruptionCount()
	{
		_serviceImpl.IncrementRomFsRemountForDataCorruptionCount();
	}

	public void IncrementRomFsUnrecoverableDataCorruptionByRemountCount()
	{
		_serviceImpl.IncrementRomFsUnrecoverableDataCorruptionByRemountCount();
	}

	public void IncrementRomFsRecoveredByInvalidateCacheCount()
	{
		_serviceImpl.IncrementRomFsRecoveredByInvalidateCacheCount();
	}

	public void IncrementRomFsUnrecoverableByGameCardAccessFailedCount()
	{
		_serviceImpl.IncrementRomFsUnrecoverableByGameCardAccessFailedCount();
	}

	private Result OpenDataStorageCore(ref SharedRef<LibHac.Fs.IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, ulong id, StorageId storageId)
	{
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			bool outIsDirectory;
			ContentAttributes outContentAttributes;
			ulong outOriginalProgramId;
			Result result = _serviceImpl.ResolveRomPath(out outIsDirectory, ref path.Ref(), out outContentAttributes, out outOriginalProgramId, id, storageId);
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				ContentAttributes outContentAttributes2;
				Result result2 = _serviceImpl.ResolveRegisteredProgramPath(ref path2.Ref(), out outContentAttributes2, id);
				using SharedRef<LibHac.Fs.IStorage> sharedRef = default(SharedRef<LibHac.Fs.IStorage>);
				using SharedRef<IAsynchronousAccessSplitter> sharedRef2 = default(SharedRef<IAsynchronousAccessSplitter>);
				if (ResultLr.ProgramNotFound.Includes(result2))
				{
					if (outIsDirectory)
					{
						return ResultFs.TargetNotFound.Log();
					}
					if (result.IsFailure())
					{
						return result.Miss();
					}
					Result result3 = _serviceImpl.OpenDataStorage(ref sharedRef.Ref, ref sharedRef2.Ref, ref outNcaDigest, ref path, outContentAttributes, FileSystemProxyType.Rom, id);
					if (result3.IsFailure())
					{
						return result3.Miss();
					}
				}
				else
				{
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					ref LibHac.Fs.Path originalNcaPath = ref result.IsSuccess() ? ref path : ref PathExtensions.GetNullRef();
					Result result4 = _serviceImpl.OpenStorageWithPatch(ref sharedRef.Ref, ref sharedRef2.Ref, ref outNcaDigest, ref originalNcaPath, outContentAttributes, ref path2, outContentAttributes2, FileSystemProxyType.Rom, outOriginalProgramId, id);
					if (result4.IsFailure())
					{
						return result4.Miss();
					}
				}
				outStorage.SetByMove(ref sharedRef.Ref);
				outStorageAccessSplitter.SetByMove(ref sharedRef2.Ref);
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result OpenDataStorageByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(programInfo.ProgramIdValue);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Hash outNcaDigest = default(Hash);
			using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
			programInfo2 = TryAcquireRomMountCountSemaphore(ref uniqueRef.Ref);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			StorageId storageId = programInfo.StorageId;
			SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
			try
			{
				SharedRef<IAsynchronousAccessSplitter> accessSplitter = default(SharedRef<IAsynchronousAccessSplitter>);
				try
				{
					programInfo2 = OpenDataStorageCore(ref baseStorage.Ref, ref accessSplitter.Ref, ref outNcaDigest, programInfo.ProgramIdValue, storageId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					using UniqueRef<IUniqueLock> uniqueRef2 = default(UniqueRef<IUniqueLock>);
					programInfo2 = TryAcquireRomDivisionSizeUnitCountSemaphore(ref uniqueRef2.Ref, ref uniqueRef.Ref, baseStorage.Get);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<IRomFileSystemAccessFailureManager> parent = GetSharedAccessFailureManagerFromThis();
					try
					{
						SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new DeepRetryStorage(ref baseStorage, ref accessSplitter, ref parent, ref uniqueRef2.Ref, in outNcaDigest, programInfo.ProgramIdValue, storageId, _serviceImpl.FsServer));
						try
						{
							SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage2, storageFlag));
							try
							{
								using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage3));
								outStorage.SetByMove(ref sharedRef.Ref);
								return Result.Success;
							}
							finally
							{
								((global::System.IDisposable)baseStorage3).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseStorage2).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)parent).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)accessSplitter).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
	}

	public Result OpenDataStorageByPath(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, in FspPath path, ContentAttributes attributes, FileSystemProxyType type)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(programInfo.ProgramIdValue);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			if (!programInfo.AccessControl.CanCall(OperationType.OpenDataStorageByPath))
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
			try
			{
				Hash outNcaDigest = default(Hash);
				using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
				programInfo2 = TryAcquireRomMountCountSemaphore(ref uniqueRef.Ref);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				LibHac.Fs.Path path2 = new LibHac.Fs.Path();
				try
				{
					programInfo2 = path2.Initialize(path.Str);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					PathFlags flags = default(PathFlags);
					flags.AllowMountName();
					programInfo2 = path2.Normalize(flags);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<IAsynchronousAccessSplitter> accessSplitter = default(SharedRef<IAsynchronousAccessSplitter>);
					try
					{
						programInfo2 = _serviceImpl.OpenDataStorage(ref baseStorage.Ref, ref accessSplitter.Ref, ref outNcaDigest, ref path2, attributes, type, 18446744073709551615uL);
						if (programInfo2.IsFailure())
						{
							return programInfo2.Miss();
						}
						using UniqueRef<IUniqueLock> uniqueRef2 = default(UniqueRef<IUniqueLock>);
						programInfo2 = TryAcquireRomDivisionSizeUnitCountSemaphore(ref uniqueRef2.Ref, ref uniqueRef.Ref, baseStorage.Get);
						if (programInfo2.IsFailure())
						{
							return programInfo2.Miss();
						}
						SharedRef<IRomFileSystemAccessFailureManager> parent = GetSharedAccessFailureManagerFromThis();
						try
						{
							SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new DeepRetryStorage(ref baseStorage, ref accessSplitter, ref parent, ref uniqueRef2.Ref, in outNcaDigest, ProgramId.InvalidId.Value, StorageId.None, _serviceImpl.FsServer));
							try
							{
								SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage2, storageFlag));
								try
								{
									using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage3));
									outStorage.SetByMove(ref sharedRef.Ref);
									return Result.Success;
								}
								finally
								{
									((global::System.IDisposable)baseStorage3).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)baseStorage2).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)parent).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)accessSplitter).Dispose();
					}
				}
				finally
				{
					path2.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
	}

	public Result OpenDataStorageByProgramId(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, ProgramId programId)
	{
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(programId.Value);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfoByProgramId = GetProgramInfoByProgramId(out var programInfo, programId.Value);
			if (programInfoByProgramId.IsFailure())
			{
				return programInfoByProgramId.Miss();
			}
			Hash outNcaDigest = default(Hash);
			using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
			programInfoByProgramId = TryAcquireRomMountCountSemaphore(ref uniqueRef.Ref);
			if (programInfoByProgramId.IsFailure())
			{
				return programInfoByProgramId.Miss();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
			try
			{
				SharedRef<IAsynchronousAccessSplitter> accessSplitter = default(SharedRef<IAsynchronousAccessSplitter>);
				try
				{
					programInfoByProgramId = OpenDataStorageCore(ref baseStorage.Ref, ref accessSplitter.Ref, ref outNcaDigest, programId.Value, programInfo.StorageId);
					if (programInfoByProgramId.IsFailure())
					{
						return programInfoByProgramId.Miss();
					}
					programInfoByProgramId = GetProgramInfo(out var programInfo2);
					if (programInfoByProgramId.IsFailure())
					{
						return programInfoByProgramId.Miss();
					}
					if (!programInfo2.AccessControl.HasContentOwnerId(programId.Value))
					{
						return ResultFs.PermissionDenied.Log();
					}
					using UniqueRef<IUniqueLock> uniqueRef2 = default(UniqueRef<IUniqueLock>);
					programInfoByProgramId = TryAcquireRomDivisionSizeUnitCountSemaphore(ref uniqueRef2.Ref, ref uniqueRef.Ref, baseStorage.Get);
					if (programInfoByProgramId.IsFailure())
					{
						return programInfoByProgramId.Miss();
					}
					SharedRef<IRomFileSystemAccessFailureManager> parent = GetSharedAccessFailureManagerFromThis();
					try
					{
						SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new DeepRetryStorage(ref baseStorage, ref accessSplitter, ref parent, ref uniqueRef2.Ref, in outNcaDigest, programId.Value, programInfo.StorageId, _serviceImpl.FsServer));
						try
						{
							SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage2, storageFlag));
							try
							{
								using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage3));
								outStorage.SetByMove(ref sharedRef.Ref);
								return Result.Success;
							}
							finally
							{
								((global::System.IDisposable)baseStorage3).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseStorage2).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)parent).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)accessSplitter).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
	}

	public Result OpenFileSystemWithId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, in FspPath path, ContentAttributes attributes, ulong id, FileSystemProxyType type)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			AccessControl accessControl = programInfo.AccessControl;
			switch (type)
			{
			case FileSystemProxyType.Logo:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountLogo).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			case FileSystemProxyType.Control:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountContentControl).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			case FileSystemProxyType.Manual:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountContentManual).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			case FileSystemProxyType.Meta:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountContentMeta).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			case FileSystemProxyType.Data:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountContentData).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			case FileSystemProxyType.Package:
				if (!accessControl.GetAccessibilityFor(AccessibilityType.MountApplicationPackage).CanRead)
				{
					return ResultFs.PermissionDenied.Log();
				}
				break;
			default:
				return ResultFs.InvalidArgument.Log();
			}
			if (type == FileSystemProxyType.Meta)
			{
				id = 18446744073709551615uL;
			}
			else if (id == 18446744073709551615uL)
			{
				return ResultFs.InvalidArgument.Log();
			}
			bool canRead = accessControl.GetAccessibilityFor(AccessibilityType.MountSystemDataPrivate).CanRead;
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				programInfo2 = path2.InitializeWithReplaceUnc(path.Str);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowMountName();
				flags.AllowWindowsPath();
				programInfo2 = path2.Normalize(flags);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				bool isDirectory = PathUtility.IsDirectoryPath(ref path);
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					programInfo2 = _serviceImpl.OpenFileSystem(ref baseFileSystem.Ref, ref path2, attributes, type, canRead, id, isDirectory);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.All));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
						try
						{
							using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem3).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				path2.Dispose();
			}
		}
	}

	public Result OpenDataFileSystemByProgramId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ProgramId programId)
	{
		Result programInfoByProgramId = GetProgramInfoByProgramId(out var programInfo, programId.Value);
		if (programInfoByProgramId.IsFailure())
		{
			return programInfoByProgramId.Miss();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfoByProgramId = OpenDataFileSystemCore(ref baseFileSystem.Ref, out var _, programInfo.ProgramId.Value, programInfo.StorageId);
			if (programInfoByProgramId.IsFailure())
			{
				return programInfoByProgramId.Miss();
			}
			programInfoByProgramId = GetProgramInfo(out var programInfo2);
			if (programInfoByProgramId.IsFailure())
			{
				return programInfoByProgramId.Miss();
			}
			if (!programInfo2.AccessControl.HasContentOwnerId(programId.Value))
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem));
			try
			{
				using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem2, allowAllOperations: false);
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenDataStorageByDataId(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, DataId dataId, StorageId storageId)
	{
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(dataId.Value);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			bool flag = storageId == StorageId.None;
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				LibHac.Fs.Path path2 = new LibHac.Fs.Path();
				try
				{
					ContentAttributes outPatchContentAttributes = ContentAttributes.None;
					ContentAttributes outContentAttributes;
					Result result;
					if (flag)
					{
						result = _serviceImpl.ResolveAddOnContentPath(ref path.Ref(), out outContentAttributes, ref path2.Ref(), out outPatchContentAttributes, dataId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					else
					{
						result = _serviceImpl.ResolveDataPath(ref path.Ref(), out outContentAttributes, dataId, storageId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					result = GetProgramInfo(out var programInfo);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					bool canRead = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountSystemDataPrivate).CanRead;
					SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
					try
					{
						SharedRef<IAsynchronousAccessSplitter> accessSplitter = default(SharedRef<IAsynchronousAccessSplitter>);
						try
						{
							if (path2.IsEmpty())
							{
								result = _serviceImpl.OpenDataStorage(ref baseStorage.Ref, ref accessSplitter.Ref, ref global::System.Runtime.CompilerServices.Unsafe.NullRef<Hash>(), ref path, outContentAttributes, FileSystemProxyType.Data, dataId.Value, canRead);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
							else
							{
								result = _serviceImpl.OpenStorageWithPatch(ref baseStorage.Ref, ref accessSplitter.Ref, ref global::System.Runtime.CompilerServices.Unsafe.NullRef<Hash>(), ref path, outContentAttributes, ref path2, outPatchContentAttributes, FileSystemProxyType.Data, dataId.Value, dataId.Value, canRead);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
							using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
							if (flag)
							{
								result = TryAcquireAddOnContentDivisionSizeUnitCountSemaphore(ref uniqueRef.Ref, baseStorage.Get);
								if (result.IsFailure())
								{
									return result.Miss();
								}
							}
							SharedRef<IRomFileSystemAccessFailureManager> parent = GetSharedAccessFailureManagerFromThis();
							try
							{
								SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new DeepRetryStorage(ref baseStorage, ref accessSplitter, ref parent, ref uniqueRef.Ref, flag, _serviceImpl.FsServer));
								try
								{
									SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage2, storageFlag));
									try
									{
										using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage3));
										outStorage.SetByMove(ref sharedRef.Ref);
										return Result.Success;
									}
									finally
									{
										((global::System.IDisposable)baseStorage3).Dispose();
									}
								}
								finally
								{
									((global::System.IDisposable)baseStorage2).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)parent).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)accessSplitter).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseStorage).Dispose();
					}
				}
				finally
				{
					path2.Dispose();
				}
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public Result OpenDataFileSystemByDataId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, DataId dataId, StorageId storageId)
	{
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(dataId.Value);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			bool flag = storageId == StorageId.None;
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				LibHac.Fs.Path path2 = new LibHac.Fs.Path();
				try
				{
					ContentAttributes outContentAttributes;
					if (flag)
					{
						ContentAttributes outPatchContentAttributes;
						Result result = _serviceImpl.ResolveAddOnContentPath(ref path.Ref(), out outContentAttributes, ref path2.Ref(), out outPatchContentAttributes, dataId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					else
					{
						Result result = _serviceImpl.ResolveDataPath(ref path.Ref(), out outContentAttributes, dataId, storageId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
					try
					{
						Result result = _serviceImpl.OpenDataFileSystem(ref baseFileSystem.Ref, ref path, outContentAttributes, FileSystemProxyType.Data, dataId.Value, isDirectory: true);
						if (!result.IsSuccess())
						{
							if (ResultFs.PathNotFound.Includes(result))
							{
								return ResultFs.TargetNotFound.LogConverted(result);
							}
							return result.Miss();
						}
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
						try
						{
							using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem2, allowAllOperations: false);
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem2).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem).Dispose();
					}
				}
				finally
				{
					path2.Dispose();
				}
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public Result OpenPatchDataStorageByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage)
	{
		return ResultFs.TargetNotFound.Log();
	}

	public Result OpenDataFileSystemWithProgramIndex(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, byte programIndex)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = _serviceImpl.ResolveRomReferenceProgramId(out var outTargetProgramId, programInfo.ProgramId, programIndex);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfo2 = OpenDataFileSystemCore(ref baseFileSystem.Ref, out var _, outTargetProgramId.Value, programInfo.StorageId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (outTargetProgramId != programInfo.ProgramId && !programInfo.AccessControl.HasContentOwnerId(outTargetProgramId.Value))
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem));
			try
			{
				using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem2, allowAllOperations: false);
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result OpenDataStorageWithProgramIndex(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, byte programIndex)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = _serviceImpl.ResolveRomReferenceProgramId(out var outTargetProgramId, programInfo.ProgramId, programIndex);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(outTargetProgramId.Value);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Hash outNcaDigest = default(Hash);
			using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
			programInfo2 = TryAcquireRomMountCountSemaphore(ref uniqueRef.Ref);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SharedRef<LibHac.Fs.IStorage> baseStorage = default(SharedRef<LibHac.Fs.IStorage>);
			try
			{
				SharedRef<IAsynchronousAccessSplitter> accessSplitter = default(SharedRef<IAsynchronousAccessSplitter>);
				try
				{
					programInfo2 = OpenDataStorageCore(ref baseStorage.Ref, ref accessSplitter.Ref, ref outNcaDigest, outTargetProgramId.Value, programInfo.StorageId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					if (programInfo.ProgramId != outTargetProgramId && !programInfo.AccessControl.HasContentOwnerId(outTargetProgramId.Value))
					{
						return ResultFs.PermissionDenied.Log();
					}
					using UniqueRef<IUniqueLock> uniqueRef2 = default(UniqueRef<IUniqueLock>);
					programInfo2 = TryAcquireRomDivisionSizeUnitCountSemaphore(ref uniqueRef2.Ref, ref uniqueRef.Ref, baseStorage.Get);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<IRomFileSystemAccessFailureManager> parent = GetSharedAccessFailureManagerFromThis();
					try
					{
						SharedRef<LibHac.Fs.IStorage> baseStorage2 = new SharedRef<LibHac.Fs.IStorage>(new DeepRetryStorage(ref baseStorage, ref accessSplitter, ref parent, ref uniqueRef2.Ref, in outNcaDigest, outTargetProgramId.Value, programInfo.StorageId, _serviceImpl.FsServer));
						try
						{
							SharedRef<LibHac.Fs.IStorage> baseStorage3 = new SharedRef<LibHac.Fs.IStorage>(new StorageLayoutTypeSetStorage(ref baseStorage2, storageFlag));
							try
							{
								using SharedRef<LibHac.FsSrv.Sf.IStorage> sharedRef = new SharedRef<LibHac.FsSrv.Sf.IStorage>(new StorageInterfaceAdapter(ref baseStorage3));
								outStorage.SetByMove(ref sharedRef.Ref);
								return Result.Success;
							}
							finally
							{
								((global::System.IDisposable)baseStorage3).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseStorage2).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)parent).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)accessSplitter).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseStorage).Dispose();
			}
		}
	}

	public Result GetRightsId(out RightsId outRightsId, ProgramId programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<RightsId>(out outRightsId);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.GetRightsId))
			{
				return ResultFs.PermissionDenied.Log();
			}
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				programInfo2 = _serviceImpl.ResolveProgramPath(out var outIsDirectory, ref path.Ref(), out var outContentAttributes, programId, storageId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				if (outIsDirectory)
				{
					return ResultFs.TargetNotFound.Log();
				}
				programInfo2 = _serviceImpl.GetRightsId(out var outRightsId2, out var _, ref path, outContentAttributes, programId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				outRightsId = outRightsId2;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public Result GetRightsIdAndKeyGenerationByPath(out RightsId outRightsId, out byte outKeyGeneration, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<RightsId, byte>(out outRightsId, out outKeyGeneration);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.GetRightsId))
			{
				return ResultFs.PermissionDenied.Log();
			}
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				programInfo2 = path2.Initialize(path.Str);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowMountName();
				flags.AllowWindowsPath();
				programInfo2 = path2.Normalize(flags);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				if (PathUtility.IsDirectoryPath(ref path))
				{
					return ResultFs.TargetNotFound.Log();
				}
				programInfo2 = _serviceImpl.GetRightsId(out var outRightsId2, out var outKeyGeneration2, ref path2, attributes, new ProgramId(18446744073709551615uL));
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				outRightsId = outRightsId2;
				outKeyGeneration = outKeyGeneration2;
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
	}

	public Result GetProgramId(out ProgramId outProgramId, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<ProgramId>(out outProgramId);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.GetProgramId))
			{
				return ResultFs.PermissionDenied.Log();
			}
			LibHac.Fs.Path path2 = new LibHac.Fs.Path();
			try
			{
				programInfo2 = path2.Initialize(path.Str);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				PathFlags flags = default(PathFlags);
				flags.AllowMountName();
				flags.AllowWindowsPath();
				programInfo2 = path2.Normalize(flags);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				if (PathUtility.IsDirectoryPath(ref path))
				{
					return ResultFs.TargetNotFound.Log();
				}
				programInfo2 = _serviceImpl.GetProgramId(out var outProgramId2, ref path2, attributes);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				outProgramId = outProgramId2;
				return Result.Success;
			}
			finally
			{
				path2.Dispose();
			}
		}
	}

	private Result OpenDataFileSystemCore(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, out bool isHostFs, ulong programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isHostFs);
		StorageLayoutType storageFlag = _serviceImpl.GetStorageFlag(programId);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				Result result = _serviceImpl.ResolveRomPath(out var outIsDirectory, ref path.Ref(), out var outContentAttributes, out var _, programId, storageId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				isHostFs = LibHac.FsSrv.Impl.Utility.IsHostFsMountName(path.GetString());
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					result = _serviceImpl.OpenDataFileSystem(ref baseFileSystem.Ref, ref path, outContentAttributes, FileSystemProxyType.Rom, programId, outIsDirectory);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
					outFileSystem.SetByMove(ref sharedRef.Ref);
					return Result.Success;
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public Result OpenContentStorageFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ContentStorageId contentStorageId)
	{
		StorageLayoutType storageFlag = ((contentStorageId == ContentStorageId.System) ? StorageLayoutType.Bis : StorageLayoutType.All);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountContentStorage);
			if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _serviceImpl.OpenContentStorageFileSystem(ref baseFileSystem.Ref, contentStorageId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
				try
				{
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AlignmentMatchableFileSystem(ref baseFileSystem2));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem4 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem3));
						try
						{
							using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem4, allowAllOperations: false);
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem4).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem3).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result RegisterExternalKey(in RightsId rightsId, in AccessKey accessKey)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.RegisterExternalKey))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.RegisterExternalKey(in rightsId, in accessKey).Ret();
	}

	public Result UnregisterExternalKey(in RightsId rightsId)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.RegisterExternalKey))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.UnregisterExternalKey(in rightsId).Ret();
	}

	public Result UnregisterAllExternalKey()
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.RegisterExternalKey))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.UnregisterAllExternalKey();
	}

	public Result RegisterUpdatePartition()
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.RegisterUpdatePartition))
		{
			return ResultFs.PermissionDenied.Log();
		}
		ulong programIdValue = programInfo.ProgramIdValue;
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			programInfo2 = _serviceImpl.ResolveRomPath(out var _, ref path.Ref(), out var outContentAttributes, out var _, programIdValue, programInfo.StorageId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			return _serviceImpl.RegisterUpdatePartition(programIdValue, ref path, outContentAttributes).Ret();
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result OpenRegisteredUpdatePartition(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.All))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountRegisteredUpdatePartition).CanRead)
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _serviceImpl.OpenRegisteredUpdatePartition(ref baseFileSystem.Ref);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.All));
				try
				{
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
					try
					{
						using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
						outFileSystem.SetByMove(ref sharedRef.Ref);
						return Result.Success;
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem3).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result IsArchivedProgram(out bool outIsArchived, ulong processId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out outIsArchived);
		Result programInfoByProcessId = GetProgramInfoByProcessId(out var programInfo, processId);
		if (programInfoByProcessId.IsFailure())
		{
			return programInfoByProcessId.Miss();
		}
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			programInfoByProcessId = _serviceImpl.ResolveProgramPath(out var _, ref path.Ref(), out var _, programInfo.ProgramId, programInfo.StorageId);
			if (programInfoByProcessId.IsFailure())
			{
				return programInfoByProcessId.Miss();
			}
			int length = ((global::System.ReadOnlySpan<byte>)new byte[4] { 46, 110, 99, 97 }).Length;
			global::System.ReadOnlySpan<byte> @string = path.GetString();
			int length2 = StringUtils.GetLength(@string, 768);
			if (length2 > length && StringUtils.CompareCaseInsensitive(@string.Slice(length2 - length), (global::System.ReadOnlySpan<byte>)new byte[4] { 46, 110, 99, 97 }) == 0)
			{
				outIsArchived = true;
				return Result.Success;
			}
			outIsArchived = false;
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed encryptionSeed)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetEncryptionSeed))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.SetSdCardEncryptionSeed(in encryptionSeed).Ret();
	}

	public Result OpenHostFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountHost);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		LibHac.Fs.Path rootPath = new LibHac.Fs.Path();
		try
		{
			programInfo2 = rootPath.Initialize(path.Str);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _serviceImpl.OpenHostFileSystem(ref baseFileSystem.Ref, ref rootPath, openCaseSensitive: false);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				PathFlags defaultPathFlags = FileSystemInterfaceAdapter.GetDefaultPathFlags();
				global::System.ReadOnlySpan<byte> span = path.Str;
				if (span.At(0) == 0)
				{
					defaultPathFlags.AllowWindowsPath();
				}
				using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem, defaultPathFlags, allowAllOperations: false);
				outFileSystem.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
		finally
		{
			rootPath.Dispose();
		}
	}

	public Result OpenSystemDataUpdateEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSystemDataUpdateEventNotifier))
		{
			return ResultFs.PermissionDenied.Log();
		}
		using UniqueRef<SystemDataUpdateEventNotifier> uniqueRef = default(UniqueRef<SystemDataUpdateEventNotifier>);
		programInfo2 = _serviceImpl.CreateNotifier(ref uniqueRef.Ref);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		outEventNotifier.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	public Result NotifySystemDataUpdateEvent()
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.NotifySystemDataUpdateEvent))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return _serviceImpl.NotifySystemDataUpdateEvent().Ret();
	}

	public Result HandleResolubleAccessFailure(out bool wasDeferred, Result nonDeferredResult)
	{
		return _serviceImpl.HandleResolubleAccessFailure(out wasDeferred, nonDeferredResult, _processId).Ret();
	}

	Result IRomFileSystemAccessFailureManager.OpenDataStorageCore(ref SharedRef<LibHac.Fs.IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref Hash outNcaDigest, ulong id, StorageId storageId)
	{
		return OpenDataStorageCore(ref outStorage, ref outStorageAccessSplitter, ref outNcaDigest, id, storageId).Ret();
	}
}
