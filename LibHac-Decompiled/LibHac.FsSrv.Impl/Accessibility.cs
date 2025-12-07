using System.Runtime.CompilerServices;

namespace LibHac.FsSrv.Impl;

public readonly struct Accessibility
{
	private readonly byte _value;

	public bool CanRead => (_value & 1) == 1;

	public bool CanWrite => ((_value >> 1) & 1) == 1;

	[MethodImpl(256)]
	public Accessibility(bool canRead, bool canWrite)
	{
		int num = (canRead ? 1 : 0);
		int num2 = (canWrite ? 1 : 0);
		_value = (byte)((num2 << 1) | num);
	}
}
