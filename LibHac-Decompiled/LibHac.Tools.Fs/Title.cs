using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Ns;
using LibHac.Tools.FsSystem.NcaUtils;
using LibHac.Tools.Ncm;

namespace LibHac.Tools.Fs;

[DebuggerDisplay("{Name}")]
public class Title
{
	[field: CompilerGenerated]
	public ulong Id
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public TitleVersion Version
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public List<SwitchFsNca> Ncas
	{
		[CompilerGenerated]
		get;
	} = new List<SwitchFsNca>();


	[field: CompilerGenerated]
	public Cnmt Metadata
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public string Name
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public BlitStruct<ApplicationControlProperty> Control
	{
		[CompilerGenerated]
		get;
	} = new BlitStruct<ApplicationControlProperty>(1);


	[field: CompilerGenerated]
	public SwitchFsNca MetaNca
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public SwitchFsNca MainNca
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public SwitchFsNca ControlNca
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	}

	[field: CompilerGenerated]
	public List<ApplicationControlProperty.Language> Languages
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		internal set;
	} = new List<ApplicationControlProperty.Language>();


	public long GetSize()
	{
		return Enumerable.Sum<SwitchFsNca>((global::System.Collections.Generic.IEnumerable<SwitchFsNca>)Ncas, (Func<SwitchFsNca, long>)((SwitchFsNca x) => x.Nca.Header.NcaSize));
	}
}
