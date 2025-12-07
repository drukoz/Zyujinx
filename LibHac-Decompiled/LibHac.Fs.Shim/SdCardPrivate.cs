using System;
using LibHac.Diag;

namespace LibHac.Fs.Shim;

public static class SdCardPrivate
{
	public const int SdCardCidSize = 16;

	public const int SdCardCidPnmSize = 5;

	public const int SdCardCidOidSize = 2;

	private const int SdCardCidMdtMonthCodeIndex = 0;

	private const int SdCardCidMdtYearCodeLowerIndex = 0;

	private const int SdCardCidMdtYearCodeUpperIndex = 1;

	private const int SdCardCidPsnIndex = 2;

	private const int SdCardCidPrvIndex = 6;

	private const int SdCardCidPnmIndex = 7;

	private const int SdCardCidOidIndex = 12;

	private const int SdCardCidMidIndex = 14;

	public unsafe static int GetMdtMonthCodeFromSdCardCid(global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		return *(byte*)cid[0] & 0xF;
	}

	public unsafe static int GetMdtYearCodeFromSdCardCid(global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		return ((*(byte*)cid[1] & 0xF) << 4) | ((*(byte*)cid[0] & 0xF0) >> 4);
	}

	public unsafe static int GetPsnFromSdCardCid(global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		return (*(byte*)cid[5] << 24) | (*(byte*)cid[4] << 16) | (*(byte*)cid[3] << 8) | *(byte*)cid[2];
	}

	public unsafe static int GetPrvFromSdCardCid(global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		return *(byte*)cid[6];
	}

	public unsafe static void GetPnmFromSdCardCid(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		Abort.DoAbortUnless(destination.Length >= 5);
		for (int i = 0; i < 5; i++)
		{
			destination[5 - i - 1] = *(byte*)cid[7 + i];
		}
	}

	public unsafe static void GetOidFromSdCardCid(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		Abort.DoAbortUnless(destination.Length >= 2);
		for (int i = 0; i < 2; i++)
		{
			destination[2 - i - 1] = *(byte*)cid[12 + i];
		}
	}

	public unsafe static int GetMidFromSdCardCid(global::System.ReadOnlySpan<byte> cid)
	{
		Abort.DoAbortUnless(cid.Length >= 16);
		return *(byte*)cid[14];
	}
}
