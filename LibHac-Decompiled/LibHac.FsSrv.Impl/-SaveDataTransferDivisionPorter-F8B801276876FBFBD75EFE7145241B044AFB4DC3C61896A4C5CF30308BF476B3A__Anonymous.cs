using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;

namespace LibHac.FsSrv.Impl;

internal static class _003CSaveDataTransferDivisionPorter_003EF8B801276876FBFBD75EFE7145241B044AFB4DC3C61896A4C5CF30308BF476B3A__Anonymous
{
	public static Result CalculateStorageHash(out InitialDataVersion2Detail.Hash outHash, out InitialDataVersion2Detail.ShortHash outHashShort1, out InitialDataVersion2Detail.ShortHash outHashShort2, LibHac.Fs.IStorage storage, global::System.Span<byte> buffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSaveDataChunkIteratorDiff(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> outIterator, in SaveDataChunkDiffInfo diffInfo, bool isExport, int count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSubStorage(ref SharedRef<LibHac.Fs.IStorage> outSubStorage, [In][RequiresLocation] ref SharedRef<SaveDataInternalStorageAccessor> internalStorageAccessor, [In][RequiresLocation] ref SharedRef<ChunkSizeCalculator> chunkSizeCalculator, int chunkIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void InheritPreviousInitialData(ref InitialDataVersion2Detail.Content initialData, in InitialDataVersion2Detail.Content previousInitialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CalculateChunkHash(out InitialDataVersion2Detail.Hash outHash, out InitialDataVersion2Detail.ShortHash outHashShort1, out InitialDataVersion2Detail.ShortHash outHashShort2, [In][RequiresLocation] ref SharedRef<SaveDataInternalStorageAccessor> internalStorageAccessor, [In][RequiresLocation] ref SharedRef<ChunkSizeCalculator> chunkSizeCalculator, int chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CalculateChunkHash(out InitialDataVersion2Detail.Hash outHash, [In][RequiresLocation] ref SharedRef<SaveDataInternalStorageAccessor> internalStorageAccessor, [In][RequiresLocation] ref SharedRef<ChunkSizeCalculator> chunkSizeCalculator, int chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result EncryptPortContext(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source, SaveDataTransferCryptoConfiguration cryptoConfig)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static byte GetDiffChunkCount(global::System.Span<bool> isDifferent, int chunkCount, bool getHalfDivisionDiff)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static byte GetCompressionRate(in InitialDataVersion2Detail.Content initialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsTheirsHashSaltUsed(in InitialDataVersion2Detail.Content initialData, in InitialDataVersion2Detail.Content originalInitialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
