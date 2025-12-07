using System;
using System.Runtime.CompilerServices;
using System.Threading;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Impl;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Sm;

namespace LibHac;

public class Horizon
{
	private ulong _currentInitialProcessId;

	private ulong _currentProcessId;

	[field: CompilerGenerated]
	internal ITickGenerator TickGenerator
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	internal ServiceManager ServiceManager
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private HorizonClient LoaderClient
	{
		[CompilerGenerated]
		get;
	}

	public Horizon(HorizonConfiguration config)
	{
		_currentProcessId = 81uL;
		TickGenerator = config.TickGenerator ?? new DefaultTickGenerator();
		ServiceManager = new ServiceManager();
		LoaderClient = CreatePrivilegedHorizonClient();
	}

	public HorizonClient CreatePrivilegedHorizonClient()
	{
		ulong num = Interlocked.Increment(ref _currentInitialProcessId);
		Abort.DoAbortUnless(num <= 80, "Created too many privileged clients.");
		return new HorizonClient(this, new ProcessId(num));
	}

	public HorizonClient CreateHorizonClient()
	{
		ulong value = Interlocked.Increment(ref _currentProcessId);
		return new HorizonClient(this, new ProcessId(value));
	}

	public HorizonClient CreateHorizonClient(ProgramLocation location, AccessControlBits.Bits fsPermissions)
	{
		AccessControlDescriptor reference = default(AccessControlDescriptor);
		AccessControlDataHeader reference2 = default(AccessControlDataHeader);
		reference.Version = 1;
		reference2.Version = 1;
		reference.AccessFlags = (ulong)fsPermissions;
		reference2.AccessFlags = (ulong)fsPermissions;
		return CreateHorizonClientImpl(location, SpanHelpers.AsReadOnlyByteSpan(ref reference2), SpanHelpers.AsReadOnlyByteSpan(ref reference));
	}

	public HorizonClient CreateHorizonClient(ProgramLocation location, global::System.ReadOnlySpan<byte> fsAccessControlData, global::System.ReadOnlySpan<byte> fsAccessControlDescriptor)
	{
		return CreateHorizonClientImpl(location, fsAccessControlData, fsAccessControlDescriptor);
	}

	private HorizonClient CreateHorizonClientImpl(ProgramLocation location, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
	{
		HorizonClient horizonClient = CreateHorizonClient();
		LoaderClient.Fs.RegisterProgram(horizonClient.ProcessId.Value, location.ProgramId, location.StorageId, accessControlData, accessControlDescriptor).ThrowIfFailure();
		return horizonClient;
	}
}
