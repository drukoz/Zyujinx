using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Kernel;

public static class IniExtract
{
	private struct KernelMap
	{
		public uint TextStartOffset;

		public uint TextEndOffset;

		public uint RodataStartOffset;

		public uint RodataEndOffset;

		public uint DataStartOffset;

		public uint DataEndOffset;

		public uint BssStartOffset;

		public uint BssEndOffset;

		public uint Ini1StartOffset;

		public uint DynamicOffset;

		public uint InitArrayStartOffset;

		public uint InitArrayEndOffset;
	}

	/// <summary>
	/// Locates and returns the offset and size of the initial process binary embedded in the kernel.
	/// The INI is only embedded in the kernel in system versions &gt;= 8.0.0.
	/// </summary>
	/// <param name="offset">When this method returns, contains the offset of
	/// the INI inside the kernel if it was found.</param>
	/// <param name="size">When this method returns, contains the size of the INI if it was found.</param>
	/// <param name="kernelStorage">An <see cref="T:LibHac.Fs.IStorage" /> containing the kernel to search.</param>
	/// <returns><see langword="true" /> if the embedded INI was found.</returns>
	public static bool TryGetIni1Offset(out int offset, out int size, IStorage kernelStorage)
	{
		offset = 0;
		size = 0;
		if (kernelStorage.GetSize(out var size2).IsFailure())
		{
			return false;
		}
		uint maxSize = (uint)size2;
		int num = 0;
		bool flag = false;
		ulong reference = 0uL;
		if (kernelStorage.Read(0L, SpanHelpers.AsByteSpan<ulong>(ref reference)).IsFailure())
		{
			return false;
		}
		if ((reference & 0xFFFFFFFFFF000000uL) == 335544320)
		{
			num = (int)((reference & 0xFFFFFF) << 2);
			flag = true;
		}
		RentedArray<byte> rentedArray = new RentedArray<byte>(4096 + global::System.Runtime.CompilerServices.Unsafe.SizeOf<KernelMap>());
		try
		{
			if (kernelStorage.Read(num, rentedArray.Span).IsFailure())
			{
				return false;
			}
			ref byte reference2 = ref MemoryMarshal.GetReference<byte>(rentedArray.Span);
			for (int i = 0; i < 4096 - global::System.Runtime.CompilerServices.Unsafe.SizeOf<KernelMap>(); i += 4)
			{
				ref KernelMap reference3 = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, KernelMap>(ref global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref reference2, i));
				uint num2 = (flag ? ((uint)(num + i)) : 0u);
				if (IsValidKernelMap(in reference3, maxSize, num2))
				{
					InitialProcessBinaryReader.IniHeader reference4 = default(InitialProcessBinaryReader.IniHeader);
					if (kernelStorage.Read(reference3.Ini1StartOffset + num2, SpanHelpers.AsByteSpan(ref reference4)).IsFailure())
					{
						return false;
					}
					if (reference4.Magic == 826887753)
					{
						offset = (int)(reference3.Ini1StartOffset + num2);
						size = reference4.Size;
						return true;
					}
				}
			}
			return false;
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	private static bool IsValidKernelMap(in KernelMap rawMap, uint maxSize, uint adj)
	{
		KernelMap kernelMap = rawMap;
		kernelMap.TextStartOffset += adj;
		kernelMap.TextEndOffset += adj;
		kernelMap.RodataStartOffset += adj;
		kernelMap.RodataEndOffset += adj;
		kernelMap.DataStartOffset += adj;
		kernelMap.DataEndOffset += adj;
		kernelMap.BssStartOffset += adj;
		kernelMap.BssEndOffset += adj;
		kernelMap.Ini1StartOffset += adj;
		kernelMap.DynamicOffset += adj;
		kernelMap.InitArrayStartOffset += adj;
		kernelMap.InitArrayStartOffset += adj;
		if (kernelMap.TextStartOffset != 0)
		{
			return false;
		}
		if (kernelMap.TextStartOffset >= kernelMap.TextEndOffset)
		{
			return false;
		}
		if ((kernelMap.TextEndOffset & 0xFFFu) != 0)
		{
			return false;
		}
		if (kernelMap.TextEndOffset > kernelMap.RodataStartOffset)
		{
			return false;
		}
		if ((kernelMap.RodataStartOffset & 0xFFFu) != 0)
		{
			return false;
		}
		if (kernelMap.RodataStartOffset >= kernelMap.RodataEndOffset)
		{
			return false;
		}
		if ((kernelMap.RodataEndOffset & 0xFFFu) != 0)
		{
			return false;
		}
		if (kernelMap.RodataEndOffset > kernelMap.DataStartOffset)
		{
			return false;
		}
		if ((kernelMap.DataStartOffset & 0xFFFu) != 0)
		{
			return false;
		}
		if (kernelMap.DataStartOffset >= kernelMap.DataEndOffset)
		{
			return false;
		}
		if (kernelMap.DataEndOffset > kernelMap.BssStartOffset)
		{
			return false;
		}
		if (kernelMap.BssStartOffset > kernelMap.BssEndOffset)
		{
			return false;
		}
		if (kernelMap.BssEndOffset > kernelMap.Ini1StartOffset)
		{
			return false;
		}
		if (kernelMap.Ini1StartOffset > maxSize - global::System.Runtime.CompilerServices.Unsafe.SizeOf<KernelMap>())
		{
			return false;
		}
		return true;
	}
}
