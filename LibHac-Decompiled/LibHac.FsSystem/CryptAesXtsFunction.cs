using System;

namespace LibHac.FsSystem;

public delegate Result CryptAesXtsFunction(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> key1, global::System.ReadOnlySpan<byte> key2, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> source);
