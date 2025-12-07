using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Impl;

namespace LibHac.FsSrv.Impl;

public struct ExportContextDetail
{
	public struct Content
	{
		public uint Magic;

		public uint Unk;

		public bool IsDiffExport;

		public Array64<long> ChunkSizes;

		public Array64<AesMac> ChunkMacs;

		public Array64<bool> IsChunkComplete;

		public InitialDataVersion2Detail InitialData;

		public SaveDataSpaceId SpaceId;

		public ulong SaveDataId;

		public long CommitId;

		public int DivisionCount;

		public long DivisionAlignment;

		public InitialDataAad InitialDataAad;

		public bool IsInitialDataComplete;

		public Array64<AesIv> ChunkIvs;

		public AesIv OuterInitialDataIv;

		public KeySeed KeySeed;

		public InitialDataVersion2Detail.Hash ThumbnailHash;

		public Array5366<byte> Reserved;
	}

	public AesGcmStreamHeader GcmStreamHeader;

	public Content DataContent;

	public AesGcmStreamTail GcmStreamTail;
}
