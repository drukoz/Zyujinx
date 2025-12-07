using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common.FixedArrays;

namespace LibHac.Gc.Impl;

public struct CardSecurityInformation
{
	public uint MemoryInterfaceMode;

	public uint AsicStatus;

	public CardId1 Id1;

	public CardId2 Id2;

	public CardUid Uid;

	public Array400<byte> Reserved;

	public Array32<byte> Mac;

	public Array1024<byte> CardCertificate;

	public CardInitialData InitialData;

	[UnscopedRef]
	public ref T1CardCertificate T1Certificate => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, T1CardCertificate>(ref MemoryMarshal.GetReference<byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array1024<byte>, byte>(ref CardCertificate, 1024)));
}
