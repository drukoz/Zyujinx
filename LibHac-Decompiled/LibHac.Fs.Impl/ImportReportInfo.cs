using LibHac.Common.FixedArrays;

namespace LibHac.Fs.Impl;

public struct ImportReportInfo
{
	public byte DiffChunkCount;

	public byte DoubleDivisionDiffChunkCount;

	public byte HalfDivisionDiffChunkCount;

	public byte CompressionRate;

	public Array28<byte> Reserved;
}
