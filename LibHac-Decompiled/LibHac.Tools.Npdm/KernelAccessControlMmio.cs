using System.Runtime.CompilerServices;

namespace LibHac.Tools.Npdm;

public struct KernelAccessControlMmio
{
	[field: CompilerGenerated]
	public ulong Address
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public ulong Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool IsRo
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool IsNormal
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public KernelAccessControlMmio(ulong address, ulong size, bool isro, bool isnormal)
	{
		Address = address;
		Size = size;
		IsRo = isro;
		IsNormal = isnormal;
	}
}
