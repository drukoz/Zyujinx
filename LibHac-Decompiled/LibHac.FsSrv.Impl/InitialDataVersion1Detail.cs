using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public struct InitialDataVersion1Detail
{
	public struct Content
	{
		public SaveDataExtraData ExtraData;

		public uint Version;

		public Array104<byte> Reserved;
	}

	public Content DataContent;

	public Array16<byte> Mac;
}
