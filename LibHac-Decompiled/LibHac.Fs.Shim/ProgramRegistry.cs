using System;
using LibHac.Common;
using LibHac.Diag;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for registering and unregistering currently running
/// processes and their permissions in the FS program registry.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class ProgramRegistry
{
	/// <inheritdoc cref="M:LibHac.FsSrv.ProgramRegistryImpl.RegisterProgram(System.UInt64,LibHac.Ncm.ProgramId,LibHac.Ncm.StorageId,LibHac.Sf.InBuffer,System.Int64,LibHac.Sf.InBuffer,System.Int64)" />
	public static Result RegisterProgram(this FileSystemClient fs, ulong processId, ProgramId programId, StorageId storageId, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		using SharedRef<IProgramRegistry> sharedRef = fs.Impl.GetProgramRegistryServiceObject();
		Result result = sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value);
		fs.Impl.AbortIfNeeded(result, "RegisterProgram");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef.Get.RegisterProgram(processId, programId, storageId, new InBuffer(accessControlData), accessControlData.Length, new InBuffer(accessControlDescriptor), accessControlDescriptor.Length);
		fs.Impl.AbortIfNeeded(result, "RegisterProgram");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <inheritdoc cref="M:LibHac.FsSrv.ProgramRegistryImpl.UnregisterProgram(System.UInt64)" />
	public static Result UnregisterProgram(this FileSystemClient fs, ulong processId)
	{
		using SharedRef<IProgramRegistry> sharedRef = fs.Impl.GetProgramRegistryServiceObject();
		Abort.DoAbortUnlessSuccess(sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value));
		Abort.DoAbortUnlessSuccess(sharedRef.Get.UnregisterProgram(processId));
		return Result.Success;
	}
}
