using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.FsSystem.Save;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Extends a save data image to a larger size. Keeps track of the extension progress by writing information about
/// the extension to an "extension context" storage.  
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class SaveDataExtender
{
	private enum State
	{
		Initial = 1,
		Extended,
		Committed
	}

	private struct Context
	{
		public uint Magic;

		public uint Version;

		public State State;

		public long AvailableSize;

		public long JournalSize;

		public long BlockSize;

		public long ExtendedSaveDataSize;
	}

	private const uint MagicCode = 1129601093u;

	private const uint Version1 = 65536u;

	private const uint Version2 = 131072u;

	private IStorage _contextStorage;

	private Context _context;

	public static long QueryContextSize()
	{
		return global::System.Runtime.CompilerServices.Unsafe.SizeOf<Context>();
	}

	public SaveDataExtender()
	{
		_contextStorage = null;
	}

	public long GetLogSize()
	{
		return JournalIntegritySaveDataFileSystemDriver.QueryExpandLogSize(_context.BlockSize, GetJournalBlockCount(), GetAvailableBlockCount());
	}

	public long GetAvailableSize()
	{
		return _context.AvailableSize;
	}

	public long GetJournalSize()
	{
		return _context.JournalSize;
	}

	public long GetExtendedSaveDataSize()
	{
		return _context.ExtendedSaveDataSize;
	}

	private uint GetAvailableBlockCount()
	{
		return (uint)BitUtil.DivideUp<long>(_context.AvailableSize, _context.BlockSize);
	}

	private uint GetJournalBlockCount()
	{
		return (uint)BitUtil.DivideUp<long>(_context.JournalSize, _context.BlockSize);
	}

	public Result InitializeContext(in JournalIntegritySaveDataParameters param, long sizeAvailable, long sizeReserved)
	{
		_context.Magic = 1129601093u;
		_context.Version = 131072u;
		_context.State = State.Initial;
		_context.AvailableSize = sizeAvailable;
		_context.JournalSize = sizeReserved;
		_context.BlockSize = param.BlockSize;
		Result result = JournalIntegritySaveDataFileSystemDriver.QueryTotalSize(out _context.ExtendedSaveDataSize, param.BlockSize, GetAvailableBlockCount(), GetJournalBlockCount(), param.CountExpandMax, param.Version);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result WriteContext(IStorage contextStorage)
	{
		Result result = contextStorage.Write(0L, SpanHelpers.AsReadOnlyByteSpan(ref _context));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = contextStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result ReadContext(IStorage contextStorage)
	{
		Result result = contextStorage.Read(0L, SpanHelpers.AsByteSpan(ref _context));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (_context.Magic != 1129601093)
		{
			return ResultFs.IncorrectSaveDataExtensionContextMagicCode.Log();
		}
		if (_context.Version == 65536)
		{
			UpdateContextV1ToV2(ref _context);
		}
		if (_context.Version != 131072)
		{
			return ResultFs.UnsupportedSaveDataVersion.Log();
		}
		State state = _context.State;
		if (state != State.Initial && state != State.Extended && state != State.Committed)
		{
			return ResultFs.InvalidSaveDataExtensionContextState.Log();
		}
		if (_context.BlockSize <= 0)
		{
			return ResultFs.InvalidSaveDataExtensionContextParameter.Log();
		}
		if (_context.ExtendedSaveDataSize <= 0)
		{
			return ResultFs.InvalidSaveDataExtensionContextParameter.Log();
		}
		_contextStorage = contextStorage;
		return Result.Success;
	}

	public Result Extend(in ValueSubStorage saveDataStorage, in ValueSubStorage logStorage, IBufferManager bufferManager, IMacGenerator macGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, uint minimumVersion)
	{
		if (_context.State == State.Initial)
		{
			Result result = JournalIntegritySaveDataFileSystemDriver.OperateExpand(in saveDataStorage, in logStorage, _context.BlockSize, GetAvailableBlockCount(), GetJournalBlockCount(), bufferManager, macGenerator, hashGeneratorFactorySelector, minimumVersion);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_context.State = State.Extended;
			result = WriteContext(_contextStorage);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		if (_context.State == State.Extended)
		{
			Result result2 = JournalIntegritySaveDataFileSystemDriver.CommitExpand(in saveDataStorage, in logStorage, _context.BlockSize, bufferManager);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			_context.State = State.Committed;
			result2 = WriteContext(_contextStorage);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
		}
		if (_context.State != State.Committed)
		{
			return ResultFs.BadState.Log();
		}
		return Result.Success;
	}

	private void UpdateContextV1ToV2(ref Context context)
	{
		context.AvailableSize *= context.BlockSize;
		context.JournalSize *= context.BlockSize;
		context.Version = 131072u;
	}
}
