using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Impl;

namespace LibHac.FsSrv.Impl;

public struct ImportContextDetail
{
	public struct Content
	{
		public uint Magic;

		public uint Unk;

		public SaveDataDivisionImporter.Mode Mode;

		public InitialDataVersion2Detail InitialData;

		public SaveDataSpaceId SpaceId;

		public ulong SourceSaveDataId;

		public ulong DestinationSaveDataId;

		public long SourceZeroCommitId;

		public long DestinationZeroCommitId;

		public UserId UserId;

		public long TimeStamp;

		public ImportReportInfo ReportInfo;

		public InitialDataVersion2Detail.Hash ThumbnailHash;

		public Array8000<byte> Reserved;
	}

	public AesGcmStreamHeader GcmStreamHeader;

	public Content DataContent;

	public AesGcmStreamTail GcmStreamTail;
}
