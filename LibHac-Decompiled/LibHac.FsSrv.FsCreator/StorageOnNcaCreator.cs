using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Opens the partitions in NCAs as <see cref="T:LibHac.Fs.IStorage" />s.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class StorageOnNcaCreator : IStorageOnNcaCreator
{
	private MemoryResource _memoryResource;

	private NcaCompressionConfiguration _compressionConfig;

	private IBufferManager _bufferManager;

	private NcaReaderInitializer _ncaReaderInitializer;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	public StorageOnNcaCreator(MemoryResource memoryResource, IBufferManager bufferManager, NcaReaderInitializer ncaReaderInitializer, in NcaCompressionConfiguration compressionConfig, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		_memoryResource = memoryResource;
		_compressionConfig = compressionConfig;
		_bufferManager = bufferManager;
		_ncaReaderInitializer = ncaReaderInitializer;
		_hashGeneratorFactorySelector = hashGeneratorFactorySelector;
	}

	public Result Create(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> ncaReader, int fsIndex)
	{
		NcaFileSystemDriver ncaFileSystemDriver = new NcaFileSystemDriver(ref ncaReader, _memoryResource, _bufferManager, _hashGeneratorFactorySelector);
		SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
		try
		{
			using SharedRef<IAsynchronousAccessSplitter> sharedRef = default(SharedRef<IAsynchronousAccessSplitter>);
			Result result = RomResultConverter.ConvertRomResult(ncaFileSystemDriver.OpenStorage(ref baseStorage.Ref, ref sharedRef.Ref, ref outHeaderReader, fsIndex));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<RomResultConvertStorage> sharedRef2 = new SharedRef<RomResultConvertStorage>(new RomResultConvertStorage(ref baseStorage));
			outStorage.SetByMove(ref sharedRef2.Ref);
			outStorageAccessSplitter.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result CreateWithPatch(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> originalNcaReader, [In][RequiresLocation] ref SharedRef<NcaReader> currentNcaReader, int fsIndex)
	{
		NcaFileSystemDriver ncaFileSystemDriver = new NcaFileSystemDriver(ref originalNcaReader, ref currentNcaReader, _memoryResource, _bufferManager, _hashGeneratorFactorySelector);
		SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
		try
		{
			using SharedRef<IAsynchronousAccessSplitter> sharedRef = default(SharedRef<IAsynchronousAccessSplitter>);
			Result result = RomResultConverter.ConvertRomResult(ncaFileSystemDriver.OpenStorage(ref baseStorage.Ref, ref sharedRef.Ref, ref outHeaderReader, fsIndex));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<RomResultConvertStorage> sharedRef2 = new SharedRef<RomResultConvertStorage>(new RomResultConvertStorage(ref baseStorage));
			outStorage.SetByMove(ref sharedRef2.Ref);
			outStorageAccessSplitter.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public Result CreateNcaReader(ref SharedRef<NcaReader> outReader, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, ContentAttributes contentAttributes)
	{
		using SharedRef<NcaReader> sharedRef = default(SharedRef<NcaReader>);
		Result result = RomResultConverter.ConvertRomResult(_ncaReaderInitializer(ref sharedRef.Ref, ref baseStorage, in _compressionConfig, _hashGeneratorFactorySelector, contentAttributes));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outReader.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	Result IStorageOnNcaCreator.Create(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> ncaReader, int fsIndex)
	{
		return Create(ref outStorage, ref outStorageAccessSplitter, ref outHeaderReader, ref ncaReader, fsIndex);
	}

	Result IStorageOnNcaCreator.CreateWithPatch(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> originalNcaReader, [In][RequiresLocation] ref SharedRef<NcaReader> currentNcaReader, int fsIndex)
	{
		return CreateWithPatch(ref outStorage, ref outStorageAccessSplitter, ref outHeaderReader, ref originalNcaReader, ref currentNcaReader, fsIndex);
	}

	Result IStorageOnNcaCreator.CreateNcaReader(ref SharedRef<NcaReader> outReader, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, ContentAttributes contentAttributes)
	{
		return CreateNcaReader(ref outReader, ref baseStorage, contentAttributes);
	}
}
