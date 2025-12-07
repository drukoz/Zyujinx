using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.FsSrv;

internal class GameCardInfo
{
	[field: CompilerGenerated]
	public byte[] RootPartitionHeaderHash
	{
		[CompilerGenerated]
		get;
	} = new byte[32];


	[field: CompilerGenerated]
	public ulong PackageId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long RootPartitionOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long RootPartitionHeaderSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long SecureAreaOffset
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public long SecureAreaSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public int UpdateVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public ulong UpdateTitleId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public GameCardAttribute Attribute
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
