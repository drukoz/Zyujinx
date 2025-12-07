using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Kernel;

public class InitialProcessBinaryReader : global::System.IDisposable
{
	public struct IniHeader
	{
		public uint Magic;

		public int Size;

		public int ProcessCount;

		public uint Reserved;
	}

	internal const uint ExpectedMagic = 826887753u;

	private const int MaxProcessCount = 80;

	private SharedRef<IStorage> _storage;

	private IniHeader _header;

	private ValueTuple<int, int>[] _offsets;

	public ref readonly IniHeader Header => ref _header;

	public int ProcessCount => _header.ProcessCount;

	public void Dispose()
	{
		_storage.Destroy();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> binaryStorage)
	{
		if (!binaryStorage.HasValue)
		{
			return ResultLibHac.NullArgument.Log();
		}
		Result size2 = binaryStorage.Get.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<IniHeader>())
		{
			return ResultLibHac.InvalidIniFileSize.Log();
		}
		size2 = binaryStorage.Get.Read(0L, SpanHelpers.AsByteSpan(ref _header));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (_header.Magic != 826887753)
		{
			return ResultLibHac.InvalidIniMagic.Log();
		}
		if ((uint)_header.ProcessCount > 80u)
		{
			return ResultLibHac.InvalidIniProcessCount.Log();
		}
		size2 = GetKipOffsets(out _offsets, ref binaryStorage, _header.ProcessCount);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		_storage.SetByCopy(ref binaryStorage);
		return Result.Success;
	}

	public Result OpenKipStorage(ref UniqueRef<IStorage> outStorage, int index)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		if ((uint)index >= _header.ProcessCount)
		{
			return ResultLibHac.ArgumentOutOfRange.Log();
		}
		ValueTuple<int, int> val = _offsets[index];
		outStorage.Reset(new SubStorage(ref _storage, val.Item1, val.Item2));
		return Result.Success;
	}

	private static Result GetKipOffsets(out ValueTuple<int, int>[] kipOffsets, [In][RequiresLocation] ref SharedRef<IStorage> iniStorage, int processCount)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<ValueTuple<int, int>[]>(out kipOffsets);
		Result size2 = iniStorage.Get.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		ValueTuple<int, int>[] array = new ValueTuple<int, int>[processCount];
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<IniHeader>();
		using KipReader kipReader = new KipReader();
		for (int i = 0; i < processCount; i++)
		{
			SharedRef<IStorage> kipData = new SharedRef<IStorage>(new SubStorage(ref iniStorage, num, size - num));
			try
			{
				size2 = kipReader.Initialize(ref kipData);
				if (size2.IsFailure())
				{
					return size2.Miss();
				}
				int fileSize = kipReader.GetFileSize();
				array[i] = new ValueTuple<int, int>(num, fileSize);
				num += fileSize;
			}
			finally
			{
				((global::System.IDisposable)kipData).Dispose();
			}
		}
		kipOffsets = array;
		return Result.Success;
	}
}
