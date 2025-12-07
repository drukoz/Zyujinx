using System;
using LibHac.Os;

namespace LibHac.GcSrv;

/// <summary>
/// Handles granting access to the game card, and keeps track of the current game card handle.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal interface IGameCardManager : global::System.IDisposable
{
	Result AcquireReadLock(ref SharedLock<ReaderWriterLock> outLock, uint handle);

	Result AcquireSecureLock(ref SharedLock<ReaderWriterLock> outLock, ref uint inOutHandle, global::System.ReadOnlySpan<byte> cardDeviceId, global::System.ReadOnlySpan<byte> cardImageHash);

	Result AcquireWriteLock(ref UniqueLock<ReaderWriterLock> outLock);

	Result HandleGameCardAccessResult(Result result);

	Result GetHandle(out uint outHandle);

	bool IsSecureMode();
}
