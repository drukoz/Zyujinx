using System;
using System.Runtime.CompilerServices;
using LibHac.Arp;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Lr;
using LibHac.Os;
using LibHac.Sm;

namespace LibHac;

public class HorizonClient : global::System.IDisposable
{
	[field: CompilerGenerated]
	private Horizon Horizon
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	internal ProcessId ProcessId
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private Lazy<ArpClient> ArpLazy
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public FileSystemClient Fs
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ServiceManagerClient Sm
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public OsState Os
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public DiagClient Diag
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public LrClient Lr
	{
		[CompilerGenerated]
		get;
	}

	public ArpClient Arp => ArpLazy.Value;

	internal HorizonClient(Horizon horizon, ProcessId processId)
	{
		Horizon = horizon;
		ProcessId = processId;
		Fs = new FileSystemClient(this);
		Sm = new ServiceManagerClient(Horizon.ServiceManager);
		Os = new OsState(this, horizon.TickGenerator);
		Diag = new DiagClient(this);
		Lr = new LrClient(this);
		ArpLazy = new Lazy<ArpClient>((Func<ArpClient>)InitArpClient, true);
	}

	public void Dispose()
	{
		Fs.Dispose();
		Lr.Dispose();
	}

	private ArpClient InitArpClient()
	{
		return new ArpClient(this);
	}
}
