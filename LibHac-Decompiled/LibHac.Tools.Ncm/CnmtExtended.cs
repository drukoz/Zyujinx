using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.Ncm;

public class CnmtExtended
{
	[field: CompilerGenerated]
	public int PrevMetaCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int PrevDeltaSetCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int DeltaSetCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int FragmentSetCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int PrevContentCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int DeltaContentCount
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtPrevMetaEntry[] PrevMetas
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtPrevDelta[] PrevDeltaSets
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtDeltaSetInfo[] DeltaSets
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtFragmentSetInfo[] FragmentSets
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtPrevContent[] PrevContents
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public CnmtContentEntry[] DeltaContents
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public FragmentMapEntry[] FragmentMap
	{
		[CompilerGenerated]
		get;
	}

	public CnmtExtended(BinaryReader reader)
	{
		PrevMetaCount = reader.ReadInt32();
		PrevDeltaSetCount = reader.ReadInt32();
		DeltaSetCount = reader.ReadInt32();
		FragmentSetCount = reader.ReadInt32();
		PrevContentCount = reader.ReadInt32();
		DeltaContentCount = reader.ReadInt32();
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 4;
		PrevMetas = new CnmtPrevMetaEntry[PrevMetaCount];
		PrevDeltaSets = new CnmtPrevDelta[PrevDeltaSetCount];
		DeltaSets = new CnmtDeltaSetInfo[DeltaSetCount];
		FragmentSets = new CnmtFragmentSetInfo[FragmentSetCount];
		PrevContents = new CnmtPrevContent[PrevContentCount];
		DeltaContents = new CnmtContentEntry[DeltaContentCount];
		for (int i = 0; i < PrevMetaCount; i++)
		{
			PrevMetas[i] = new CnmtPrevMetaEntry(reader);
		}
		for (int j = 0; j < PrevDeltaSetCount; j++)
		{
			PrevDeltaSets[j] = new CnmtPrevDelta(reader);
		}
		for (int k = 0; k < DeltaSetCount; k++)
		{
			DeltaSets[k] = new CnmtDeltaSetInfo(reader);
		}
		for (int l = 0; l < FragmentSetCount; l++)
		{
			FragmentSets[l] = new CnmtFragmentSetInfo(reader);
		}
		for (int m = 0; m < PrevContentCount; m++)
		{
			PrevContents[m] = new CnmtPrevContent(reader);
		}
		for (int n = 0; n < DeltaContentCount; n++)
		{
			DeltaContents[n] = new CnmtContentEntry(reader);
		}
		int num = Enumerable.Sum<CnmtFragmentSetInfo>((global::System.Collections.Generic.IEnumerable<CnmtFragmentSetInfo>)FragmentSets, (Func<CnmtFragmentSetInfo, int>)((CnmtFragmentSetInfo x) => x.FragmentCount));
		FragmentMap = new FragmentMapEntry[num];
		for (int num2 = 0; num2 < num; num2++)
		{
			FragmentMap[num2] = new FragmentMapEntry(reader);
		}
	}
}
