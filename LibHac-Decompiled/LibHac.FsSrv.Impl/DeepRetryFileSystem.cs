using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

public class DeepRetryFileSystem : ForwardingFileSystem
{
	private WeakRef<DeepRetryFileSystem> _selfReference;

	private SharedRef<IRomFileSystemAccessFailureManager> _accessFailureManager;

	protected DeepRetryFileSystem([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IRomFileSystemAccessFailureManager> accessFailureManager)
		: base(ref baseFileSystem)
	{
		_accessFailureManager = SharedRef<IRomFileSystemAccessFailureManager>.CreateCopy(ref accessFailureManager);
	}

	public static SharedRef<IFileSystem> CreateShared([In][RequiresLocation] ref SharedRef<IFileSystem> baseFileSystem, [In][RequiresLocation] ref SharedRef<IRomFileSystemAccessFailureManager> accessFailureManager)
	{
		SharedRef<DeepRetryFileSystem> other = new SharedRef<DeepRetryFileSystem>(new DeepRetryFileSystem(ref baseFileSystem, ref accessFailureManager));
		try
		{
			other.Get._selfReference.Set(ref other);
			return SharedRef<IFileSystem>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public override void Dispose()
	{
		_accessFailureManager.Destroy();
		_selfReference.Destroy();
		base.Dispose();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		return base.DoOpenFile(ref outFile, ref path, mode);
	}
}
