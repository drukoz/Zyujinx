using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class NcaFileSystemDriver : global::System.IDisposable
{
	[NonCopyableDisposable]
	public struct StorageContext : global::System.IDisposable
	{
		public bool OpenRawStorage;

		public SharedRef<IStorage> BodySubStorage;

		public SharedRef<SparseStorage> CurrentSparseStorage;

		public SharedRef<IStorage> SparseStorageMetaStorage;

		public SharedRef<SparseStorage> OriginalSparseStorage;

		public SharedRef<IStorage> AesCtrExStorageMetaStorage;

		public SharedRef<IStorage> AesCtrExStorageDataStorage;

		public SharedRef<AesCtrCounterExtendedStorage> AesCtrExStorage;

		public SharedRef<IStorage> IndirectStorageMetaStorage;

		public SharedRef<IndirectStorage> IndirectStorage;

		public SharedRef<IStorage> FsDataStorage;

		public SharedRef<IStorage> CompressedStorageMetaStorage;

		public SharedRef<CompressedStorage> CompressedStorage;

		public SharedRef<IStorage> PatchLayerInfoStorage;

		public SharedRef<IStorage> SparseLayerInfoStorage;

		public void Dispose()
		{
			BodySubStorage.Destroy();
			CurrentSparseStorage.Destroy();
			SparseStorageMetaStorage.Destroy();
			OriginalSparseStorage.Destroy();
			AesCtrExStorageMetaStorage.Destroy();
			AesCtrExStorageDataStorage.Destroy();
			AesCtrExStorage.Destroy();
			IndirectStorageMetaStorage.Destroy();
			IndirectStorage.Destroy();
			FsDataStorage.Destroy();
			CompressedStorageMetaStorage.Destroy();
			CompressedStorage.Destroy();
			PatchLayerInfoStorage.Destroy();
			SparseLayerInfoStorage.Destroy();
		}
	}

	private enum AlignmentStorageRequirement
	{
		CacheBlockSize,
		None
	}

	public NcaFileSystemDriver([In][RequiresLocation] ref SharedRef<NcaReader> ncaReader, MemoryResource allocator, IBufferManager bufferManager, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public NcaFileSystemDriver([In][RequiresLocation] ref SharedRef<NcaReader> originalNcaReader, [In][RequiresLocation] ref SharedRef<NcaReader> currentNcaReader, MemoryResource allocator, IBufferManager bufferManager, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, int fsIndex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result OpenStorageImpl(ref SharedRef<IStorage> outStorage, ref NcaFsHeaderReader outHeaderReader, int fsIndex, ref StorageContext storageContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result OpenIndirectableStorageAsOriginal(ref SharedRef<IStorage> outStorage, in NcaFsHeaderReader headerReader, ref StorageContext storageContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateBodySubStorage(ref SharedRef<IStorage> outStorage, long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateAesCtrStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, in NcaAesCtrUpperIv upperIv, AlignmentStorageRequirement alignmentRequirement)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateAesXtsStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSparseStorageMetaStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, in NcaAesCtrUpperIv upperIv, in NcaSparseInfo sparseInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSparseStorageMetaStorageWithVerification(ref SharedRef<IStorage> outStorage, ref SharedRef<IStorage> outLayerInfoStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, NcaFsHeader.EncryptionType encryptionType, in NcaAesCtrUpperIv upperIv, in NcaSparseInfo sparseInfo, in NcaMetaDataHashDataInfo metaDataHashDataInfo, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSparseStorageCore(ref SharedRef<SparseStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long baseStorageSize, [In][RequiresLocation] ref SharedRef<IStorage> sparseStorageMetaStorage, in NcaSparseInfo sparseInfo, bool hasExternalInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSparseStorage(ref SharedRef<IStorage> outStorage, out long outFsDataOffset, ref SharedRef<SparseStorage> outSparseStorage, ref SharedRef<IStorage> outSparseStorageMetaStorage, int index, in NcaAesCtrUpperIv upperIv, in NcaSparseInfo sparseInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSparseStorageWithVerification(ref SharedRef<IStorage> outStorage, out long outFsDataOffset, ref SharedRef<SparseStorage> outSparseStorage, ref SharedRef<IStorage> outSparseStorageMetaStorage, ref SharedRef<IStorage> outLayerInfoStorage, int index, NcaFsHeader.EncryptionType encryptionType, in NcaAesCtrUpperIv upperIv, in NcaSparseInfo sparseInfo, in NcaMetaDataHashDataInfo metaDataHashDataInfo, NcaFsHeader.MetaDataHashType metaDataHashType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreatePatchMetaStorage(ref SharedRef<IStorage> outAesCtrExMetaStorage, ref SharedRef<IStorage> outIndirectMetaStorage, ref SharedRef<IStorage> outLayerInfoStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, NcaFsHeader.EncryptionType encryptionType, in NcaAesCtrUpperIv upperIv, in NcaPatchInfo patchInfo, in NcaMetaDataHashDataInfo metaDataHashDataInfo, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateAesCtrExStorageMetaStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, NcaFsHeader.EncryptionType encryptionType, in NcaAesCtrUpperIv upperIv, in NcaPatchInfo patchInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateAesCtrExStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<AesCtrCounterExtendedStorage> outAesCtrExStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, [In][RequiresLocation] ref SharedRef<IStorage> aesCtrExMetaStorage, long counterOffset, in NcaAesCtrUpperIv upperIv, in NcaPatchInfo patchInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateIndirectStorageMetaStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaPatchInfo patchInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateIndirectStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<IndirectStorage> outIndirectStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, [In][RequiresLocation] ref SharedRef<IStorage> originalDataStorage, [In][RequiresLocation] ref SharedRef<IStorage> indirectStorageMetaStorage, in NcaPatchInfo patchInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateSha256Storage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaFsHeader.HashData.HierarchicalSha256Data sha256Data, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateIntegrityVerificationStorage(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaFsHeader.HashData.IntegrityMetaInfo metaInfo, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateIntegrityVerificationStorageForMeta(ref SharedRef<IStorage> outStorage, ref SharedRef<IStorage> outLayerInfoStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, in NcaMetaDataHashDataInfo metaDataHashDataInfo, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateIntegrityVerificationStorageImpl(ref SharedRef<IStorage> outStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaFsHeader.HashData.IntegrityMetaInfo metaInfo, long layerInfoOffset, int maxDataCacheEntries, int maxHashCacheEntries, sbyte bufferLevel, IHash256GeneratorFactory hashGeneratorFactory)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CreateCompressedStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<CompressedStorage> outCompressedStorage, ref SharedRef<IStorage> outMetaStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaCompressionInfo compressionInfo, GetDecompressorFunction getDecompressor, MemoryResource allocator, IBufferManager bufferManager)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateCompressedStorage(ref SharedRef<IStorage> outStorage, ref SharedRef<CompressedStorage> outCompressedStorage, ref SharedRef<IStorage> outMetaStorage, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaCompressionInfo compressionInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateRegionSwitchStorage(ref SharedRef<IStorage> outStorage, in NcaFsHeaderReader headerReader, [In][RequiresLocation] ref SharedRef<IStorage> insideRegionStorage, [In][RequiresLocation] ref SharedRef<IStorage> outsideRegionStorage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
