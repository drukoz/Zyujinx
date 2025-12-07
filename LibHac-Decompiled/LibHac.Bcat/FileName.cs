using System;
using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Bcat;

public struct FileName
{
	private const int MaxSize = 32;

	public Array32<byte> Value;

	public unsafe readonly bool IsValid()
	{
		global::System.ReadOnlySpan<byte> readOnlySpan = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in Value, 32);
		int i;
		for (i = 0; i < readOnlySpan.Length && *(bool*)readOnlySpan[i]; i++)
		{
			if (!StringUtils.IsDigit(*(byte*)readOnlySpan[i]) && !StringUtils.IsAlpha(*(byte*)readOnlySpan[i]) && *(byte*)readOnlySpan[i] != 95 && *(byte*)readOnlySpan[i] != 46)
			{
				return false;
			}
		}
		if (i == 0 || i == 32)
		{
			return false;
		}
		if (*(bool*)readOnlySpan[i])
		{
			return false;
		}
		return *(byte*)readOnlySpan[i - 1] != 46;
	}

	public readonly string ToString()
	{
		return StringUtils.Utf8ZToString(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in Value, 32));
	}
}
