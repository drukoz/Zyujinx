using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Ncm;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Contains the program ID, storage location and FS permissions of a running process.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ProgramInfo
{
	private readonly ulong _processId;

	[field: CompilerGenerated]
	public ProgramId ProgramId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public StorageId StorageId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public AccessControl AccessControl
	{
		[CompilerGenerated]
		get;
	}

	public ulong ProgramIdValue => ProgramId.Value;

	private static global::System.ReadOnlySpan<byte> InitialProcessAccessControlDataHeader => (global::System.ReadOnlySpan<byte>)new byte[28]
	{
		1, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 128, 28, 0, 0, 0, 0, 0, 0, 0,
		28, 0, 0, 0, 0, 0, 0, 0
	};

	private static global::System.ReadOnlySpan<byte> InitialProcessAccessControlDescriptor => (global::System.ReadOnlySpan<byte>)new byte[44]
	{
		1, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 128, 0, 0, 0, 0, 0, 0, 0, 0,
		255, 255, 255, 255, 255, 255, 255, 255, 0, 0,
		0, 0, 0, 0, 0, 0, 255, 255, 255, 255,
		255, 255, 255, 255
	};

	private ProgramInfo(FileSystemServer fsServer, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		_processId = 0uL;
		AccessControl = new AccessControl(fsServer, accessControlData, accessControlDescriptor, 18446744073709551615uL);
		ProgramId = default(ProgramId);
		StorageId = StorageId.None;
	}

	public ProgramInfo(FileSystemServer fsServer, ulong processId, ProgramId programId, StorageId storageId, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		_processId = processId;
		AccessControl = new AccessControl(fsServer, accessControlData, accessControlDescriptor);
		ProgramId = programId;
		StorageId = storageId;
	}

	public bool Contains(ulong processId)
	{
		return _processId == processId;
	}

	public static ProgramInfo GetProgramInfoForInitialProcess(FileSystemServer fsSrv)
	{
		ref ProgramInfoGlobals programInfo = ref fsSrv.Globals.ProgramInfo;
		using (InitializationGuard initializationGuard = new InitializationGuard(ref programInfo.ProgramInfoForInitialProcessInitGuard, fsSrv.Globals.InitMutex))
		{
			if (!initializationGuard.IsInitialized)
			{
				programInfo.ProgramInfoForInitialProcess = new ProgramInfo(fsSrv, InitialProcessAccessControlDataHeader, InitialProcessAccessControlDescriptor);
			}
		}
		return programInfo.ProgramInfoForInitialProcess;
	}
}
