using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Spl;
using LibHac.Util;

namespace LibHac.Common.Keys;

public static class ExternalKeyReader
{
	[DebuggerDisplay("{Name}")]
	private struct SpecificKeyInfo
	{
		public KeyInfo Key;

		public int Index;

		public bool IsDev;

		public string Name => Key.Name;

		public SpecificKeyInfo(KeyInfo info, int index, bool isDev)
		{
			Key = info;
			Index = index;
			IsDev = isDev;
		}
	}

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	private ref struct KvPairReaderContext
	{
		public TextReader Reader;

		public global::System.Span<char> Buffer;

		public global::System.Span<char> CurrentKey;

		public global::System.Span<char> CurrentValue;

		public int BufferPos;

		public bool NeedFillBuffer;

		public bool HasReadEndOfFile;

		public bool SkipNextLine;

		public KvPairReaderContext(TextReader reader, global::System.Span<char> buffer)
		{
			Reader = reader;
			Buffer = buffer;
			CurrentKey = default(global::System.Span<char>);
			CurrentValue = default(global::System.Span<char>);
			BufferPos = buffer.Length;
			NeedFillBuffer = true;
			HasReadEndOfFile = false;
			SkipNextLine = false;
		}
	}

	private enum ReaderStatus
	{
		ReadKey,
		NoKeyRead,
		ReadComment,
		Finished,
		LineTooLong,
		Error
	}

	private enum ReaderState
	{
		Initial,
		Comment,
		Key,
		WhiteSpace1,
		Delimiter,
		Value,
		WhiteSpace2,
		Success,
		CommentSuccess,
		Error
	}

	private const int ReadBufferSize = 2048;

	private const int TitleKeySize = 16;

	/// <summary>
	/// Loads keys from key files into an existing <see cref="T:LibHac.Common.Keys.KeySet" />. Missing keys will be
	/// derived from existing keys if possible. Any <see langword="null" /> file names will be skipped.
	/// </summary>
	/// <param name="keySet">The <see cref="T:LibHac.Common.Keys.KeySet" /> where the loaded keys will be placed.</param>
	/// <param name="filename">The path of the file containing common keys. Can be <see langword="null" />.</param>
	/// <param name="titleKeysFilename">The path of the file containing title keys. Can be <see langword="null" />.</param>
	/// <param name="consoleKeysFilename">The path of the file containing device-unique keys. Can be <see langword="null" />.</param>
	/// <param name="logger">An optional logger that key-parsing errors will be written to.</param>
	public static void ReadKeyFile(KeySet keySet, string filename, string titleKeysFilename = null, string consoleKeysFilename = null, IProgressReport logger = null)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected O, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected O, but got Unknown
		List<KeyInfo> keyList = DefaultKeySet.CreateKeyList();
		if (filename != null)
		{
			FileStream val = new FileStream(filename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadMainKeys(keySet, (Stream)(object)val, keyList, logger);
			}
			finally
			{
				((global::System.IDisposable)val)?.Dispose();
			}
		}
		if (consoleKeysFilename != null)
		{
			FileStream val2 = new FileStream(consoleKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadMainKeys(keySet, (Stream)(object)val2, keyList, logger);
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		if (titleKeysFilename != null)
		{
			FileStream val3 = new FileStream(titleKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadTitleKeys(keySet, (Stream)(object)val3, logger);
			}
			finally
			{
				((global::System.IDisposable)val3)?.Dispose();
			}
		}
		keySet.DeriveKeys(logger);
	}

	/// <summary>
	/// Loads keys from key files into an existing <see cref="T:LibHac.Common.Keys.KeySet" />. Missing keys will be
	/// derived from existing keys if possible. Any <see langword="null" /> file names will be skipped.
	/// </summary>
	/// <param name="keySet">The <see cref="T:LibHac.Common.Keys.KeySet" /> where the loaded keys will be placed.</param>
	/// <param name="prodKeysFilename">The path of the file containing common prod keys. Can be <see langword="null" />.</param>
	/// <param name="devKeysFilename">The path of the file containing common dev keys. Can be <see langword="null" />.</param>
	/// <param name="titleKeysFilename">The path of the file containing title keys. Can be <see langword="null" />.</param>
	/// <param name="consoleKeysFilename">The path of the file containing device-unique keys. Can be <see langword="null" />.</param>
	/// <param name="logger">An optional logger that key-parsing errors will be written to.</param>
	public static void ReadKeyFile(KeySet keySet, string prodKeysFilename = null, string devKeysFilename = null, string titleKeysFilename = null, string consoleKeysFilename = null, IProgressReport logger = null)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected O, but got Unknown
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected O, but got Unknown
		KeySet.Mode currentMode = keySet.CurrentMode;
		List<KeyInfo> keyList = DefaultKeySet.CreateKeyList();
		if (prodKeysFilename != null)
		{
			keySet.SetMode(KeySet.Mode.Prod);
			FileStream val = new FileStream(prodKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadMainKeys(keySet, (Stream)(object)val, keyList, logger);
			}
			finally
			{
				((global::System.IDisposable)val)?.Dispose();
			}
		}
		if (devKeysFilename != null)
		{
			keySet.SetMode(KeySet.Mode.Dev);
			FileStream val2 = new FileStream(devKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadMainKeys(keySet, (Stream)(object)val2, keyList, logger);
			}
			finally
			{
				((global::System.IDisposable)val2)?.Dispose();
			}
		}
		keySet.SetMode(currentMode);
		if (consoleKeysFilename != null)
		{
			FileStream val3 = new FileStream(consoleKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadMainKeys(keySet, (Stream)(object)val3, keyList, logger);
			}
			finally
			{
				((global::System.IDisposable)val3)?.Dispose();
			}
		}
		if (titleKeysFilename != null)
		{
			FileStream val4 = new FileStream(titleKeysFilename, (FileMode)3, (FileAccess)1);
			try
			{
				ReadTitleKeys(keySet, (Stream)(object)val4, logger);
			}
			finally
			{
				((global::System.IDisposable)val4)?.Dispose();
			}
		}
		keySet.DeriveKeys(logger);
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Common.Keys.KeySet" /> initialized with the key files specified and any keys included in the library.
	/// Missing keys will be derived from existing keys if possible. Any <see langword="null" /> file names will be skipped.
	/// </summary>
	/// <param name="filename">The path of the file containing common keys. Can be <see langword="null" />.</param>
	/// <param name="titleKeysFilename">The path of the file containing title keys. Can be <see langword="null" />.</param>
	/// <param name="consoleKeysFilename">The path of the file containing device-unique keys. Can be <see langword="null" />.</param>
	/// <param name="logger">An optional logger that key-parsing errors will be written to.</param>
	/// <param name="mode">Specifies whether the keys being read are dev or prod keys.</param>
	/// <returns>The created <see cref="T:LibHac.Common.Keys.KeySet" />.</returns>
	public static KeySet ReadKeyFile(string filename, string titleKeysFilename = null, string consoleKeysFilename = null, IProgressReport logger = null, KeySet.Mode mode = KeySet.Mode.Prod)
	{
		KeySet keySet = KeySet.CreateDefaultKeySet();
		keySet.SetMode(mode);
		ReadKeyFile(keySet, filename, titleKeysFilename, consoleKeysFilename, logger);
		return keySet;
	}

	/// <summary>
	/// Loads non-title keys from a <see cref="T:System.IO.TextReader" /> into an existing <see cref="T:LibHac.Common.Keys.KeySet" />.
	/// Missing keys will not be derived.
	/// </summary>
	/// <param name="keySet">The <see cref="T:LibHac.Common.Keys.KeySet" /> where the loaded keys will be placed.</param>
	/// <param name="reader">A <see cref="T:System.IO.Stream" /> containing the keys to load.</param>
	/// <param name="keyList">A list of all the keys that will be loaded into the key set.
	/// <see cref="M:LibHac.Common.Keys.DefaultKeySet.CreateKeyList" /> will create a list containing all loadable keys.</param>
	/// <param name="logger">An optional logger that key-parsing errors will be written to.</param>
	public static void ReadMainKeys(KeySet keySet, Stream reader, List<KeyInfo> keyList, IProgressReport logger = null)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		if (reader == null)
		{
			return;
		}
		StreamReader val = new StreamReader(reader);
		try
		{
			global::System.Span<char> buffer = stackalloc char[2048];
			KvPairReaderContext reader2 = new KvPairReaderContext((TextReader)(object)val, buffer);
			while (true)
			{
				switch (GetKeyValuePair(ref reader2))
				{
				case ReaderStatus.Error:
					logger?.LogMessage("Invalid line in key data: \"" + ((object)reader2.CurrentKey).ToString() + "\"");
					break;
				case ReaderStatus.ReadKey:
				{
					if (!TryGetKeyInfo(out var info, keyList, global::System.Span<char>.op_Implicit(reader2.CurrentKey)))
					{
						logger?.LogMessage("Failed to match key " + ((object)reader2.CurrentKey).ToString());
						break;
					}
					global::System.Span<byte> outputBytes;
					if (info.IsDev && keySet.CurrentMode == KeySet.Mode.Prod)
					{
						keySet.SetMode(KeySet.Mode.Dev);
						outputBytes = info.Key.Getter(keySet, info.Index);
						keySet.SetMode(KeySet.Mode.Prod);
					}
					else
					{
						outputBytes = info.Key.Getter(keySet, info.Index);
					}
					if (reader2.CurrentValue.Length != outputBytes.Length * 2)
					{
						logger?.LogMessage($"Key {((object)reader2.CurrentKey).ToString()} has incorrect size {reader2.CurrentValue.Length}. Must be {outputBytes.Length * 2} hex digits.");
					}
					else if (!StringUtils.TryFromHexString(global::System.Span<char>.op_Implicit(reader2.CurrentValue), outputBytes))
					{
						outputBytes.Clear();
						logger?.LogMessage($"Key {((object)reader2.CurrentKey).ToString()} has an invalid value. Must be {outputBytes.Length * 2} hex digits.");
					}
					break;
				}
				case ReaderStatus.Finished:
					return;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	/// <summary>
	/// Loads title keys from a <see cref="T:System.IO.TextReader" /> into an existing <see cref="T:LibHac.Common.Keys.KeySet" />.
	/// </summary>
	/// <param name="keySet">The <see cref="T:LibHac.Common.Keys.KeySet" /> where the loaded keys will be placed.</param>
	/// <param name="reader">A <see cref="T:System.IO.Stream" /> containing the keys to load.</param>
	/// <param name="logger">An optional logger that key-parsing errors will be written to.</param>
	public static void ReadTitleKeys(KeySet keySet, Stream reader, IProgressReport logger = null)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		if (reader == null)
		{
			return;
		}
		StreamReader val = new StreamReader(reader);
		try
		{
			global::System.Span<char> buffer = stackalloc char[2048];
			KvPairReaderContext reader2 = new KvPairReaderContext((TextReader)(object)val, buffer);
			keySet.ExternalKeySet.EnsureCapacity((int)reader.Length / 67);
			while (true)
			{
				switch (GetKeyValuePair(ref reader2))
				{
				case ReaderStatus.Error:
					logger?.LogMessage("Invalid line in key data: \"" + ((object)reader2.CurrentKey).ToString() + "\"");
					Debugger.Break();
					break;
				case ReaderStatus.ReadKey:
					if (reader2.CurrentKey.Length != 32)
					{
						logger?.LogMessage($"Rights ID {((object)reader2.CurrentKey).ToString()} has incorrect size {reader2.CurrentKey.Length}. (Expected {32})");
					}
					else if (reader2.CurrentValue.Length != 32)
					{
						logger?.LogMessage($"Title key {((object)reader2.CurrentValue).ToString()} has incorrect size {reader2.CurrentValue.Length}. (Expected {32})");
					}
					else
					{
						RightsId reference = default(RightsId);
						AccessKey reference2 = default(AccessKey);
						if (!StringUtils.TryFromHexString(global::System.Span<char>.op_Implicit(reader2.CurrentKey), SpanHelpers.AsByteSpan(ref reference)))
						{
							logger?.LogMessage("Invalid rights ID \"" + ((object)reader2.CurrentKey).ToString() + "\" in title key file");
						}
						else if (!StringUtils.TryFromHexString(global::System.Span<char>.op_Implicit(reader2.CurrentValue), SpanHelpers.AsByteSpan(ref reference2)))
						{
							logger?.LogMessage("Invalid title key \"" + ((object)reader2.CurrentValue).ToString() + "\" in title key file");
						}
						else
						{
							keySet.ExternalKeySet.Add(reference, reference2).ThrowIfFailure();
						}
					}
					break;
				case ReaderStatus.Finished:
					return;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	private static ReaderStatus GetKeyValuePair(ref KvPairReaderContext reader)
	{
		global::System.Span<char> span = reader.Buffer;
		if (reader.BufferPos == span.Length && reader.HasReadEndOfFile)
		{
			return ReaderStatus.Finished;
		}
		if (reader.NeedFillBuffer)
		{
			span.Slice(reader.BufferPos).CopyTo(span);
			int num = reader.Reader.ReadBlock(span.Slice(span.Length - reader.BufferPos));
			if (num != reader.BufferPos)
			{
				span = (reader.Buffer = span.Slice(0, span.Length - reader.BufferPos + num));
				reader.HasReadEndOfFile = true;
			}
			reader.NeedFillBuffer = false;
			reader.BufferPos = 0;
		}
		if (reader.SkipNextLine)
		{
			while (reader.BufferPos < span.Length && !IsEndOfLine(span[reader.BufferPos]))
			{
				reader.BufferPos++;
			}
			if (reader.BufferPos < span.Length)
			{
				reader.SkipNextLine = false;
			}
		}
		while (reader.BufferPos < span.Length && IsEndOfLine(span[reader.BufferPos]))
		{
			reader.BufferPos++;
		}
		ReaderState readerState = ReaderState.Initial;
		int num2 = -1;
		int num3 = -1;
		int num4 = -1;
		int num5 = -1;
		int i;
		for (i = reader.BufferPos; i < span.Length; i++)
		{
			char c2 = span[i];
			switch (readerState)
			{
			case ReaderState.Initial:
				if (IsWhiteSpace(c2))
				{
					continue;
				}
				if (IsValidNameChar(c2))
				{
					readerState = ReaderState.Key;
					num2 = i;
					do
					{
						ToLower(ref span[i]);
						i++;
					}
					while (i < span.Length && IsValidNameChar(span[i]));
					i--;
					continue;
				}
				if (c2 == '#')
				{
					readerState = ReaderState.Comment;
					num2 = i;
					continue;
				}
				if (IsEndOfLine(c2))
				{
					reader.BufferPos = i;
					continue;
				}
				goto IL_02f1;
			case ReaderState.Key:
				if (IsWhiteSpace(c2))
				{
					readerState = ReaderState.WhiteSpace1;
					num3 = i - num2;
					continue;
				}
				if (IsDelimiter(c2))
				{
					readerState = ReaderState.Delimiter;
					num3 = i - num2;
					continue;
				}
				goto IL_02f1;
			case ReaderState.WhiteSpace1:
				if (IsWhiteSpace(c2))
				{
					continue;
				}
				if (IsDelimiter(c2))
				{
					readerState = ReaderState.Delimiter;
					continue;
				}
				goto IL_02f1;
			case ReaderState.Delimiter:
				if (IsWhiteSpace(c2))
				{
					continue;
				}
				if (StringUtils.IsHexDigit((byte)c2))
				{
					readerState = ReaderState.Value;
					num4 = i;
					do
					{
						i++;
					}
					while (i < span.Length && !IsEndOfLine(span[i]) && !IsWhiteSpace(span[i]));
					i--;
					continue;
				}
				goto IL_02f1;
			case ReaderState.Value:
				if (IsEndOfLine(c2))
				{
					readerState = ReaderState.Success;
					num5 = i - num4;
				}
				else if (IsWhiteSpace(c2))
				{
					readerState = ReaderState.WhiteSpace2;
					num5 = i - num4;
					continue;
				}
				break;
			case ReaderState.WhiteSpace2:
				if (IsWhiteSpace(c2))
				{
					continue;
				}
				if (IsEndOfLine(c2))
				{
					readerState = ReaderState.Success;
				}
				break;
			case ReaderState.Comment:
				if (!IsEndOfLine(c2))
				{
					continue;
				}
				num3 = i - num2;
				readerState = ReaderState.CommentSuccess;
				break;
			case ReaderState.Error:
				{
					if (!IsEndOfLine(c2))
					{
						continue;
					}
					break;
				}
				IL_02f1:
				readerState = ReaderState.Error;
				continue;
			}
			break;
		}
		if (i == span.Length && !reader.HasReadEndOfFile)
		{
			reader.NeedFillBuffer = true;
			if (reader.BufferPos == 0 || reader.SkipNextLine)
			{
				reader.BufferPos = i;
				reader.SkipNextLine = true;
				return ReaderStatus.LineTooLong;
			}
			return ReaderStatus.NoKeyRead;
		}
		if (readerState == ReaderState.Value || readerState == ReaderState.WhiteSpace2)
		{
			if (readerState == ReaderState.Value)
			{
				num5 = i - num4;
			}
			readerState = ReaderState.Success;
		}
		if (readerState == ReaderState.Comment)
		{
			num3 = i - num2;
			readerState = ReaderState.CommentSuccess;
		}
		switch (readerState)
		{
		case ReaderState.Initial:
			reader.BufferPos = i;
			return ReaderStatus.NoKeyRead;
		case ReaderState.Success:
			reader.CurrentKey = reader.Buffer.Slice(num2, num3);
			reader.CurrentValue = reader.Buffer.Slice(num4, num5);
			reader.BufferPos = i;
			return ReaderStatus.ReadKey;
		case ReaderState.CommentSuccess:
			reader.CurrentKey = reader.Buffer.Slice(num2, num3);
			reader.BufferPos = i;
			return ReaderStatus.ReadComment;
		default:
			reader.CurrentKey = reader.Buffer.Slice(reader.BufferPos, i - reader.BufferPos);
			reader.BufferPos = i;
			return ReaderStatus.Error;
		}
		[CompilerGenerated]
		static bool IsDelimiter(char c)
		{
			if (c != '=')
			{
				return c == ',';
			}
			return true;
		}
		[CompilerGenerated]
		static bool IsEndOfLine(char c)
		{
			if (c != 0 && c != '\r')
			{
				return c == '\n';
			}
			return true;
		}
		[CompilerGenerated]
		static bool IsWhiteSpace(char c)
		{
			if (c != ' ')
			{
				return c == '\t';
			}
			return true;
		}
		[CompilerGenerated]
		static void ToLower(ref char c)
		{
			if (c != '_')
			{
				c |= ' ';
			}
		}
	}

	[MethodImpl(256)]
	private static bool IsValidNameChar(char c)
	{
		if ((uint)((c | 0x20) - 97) > 25u && (uint)(c - 48) > 9u)
		{
			return c == '_';
		}
		return true;
	}

	private static bool TryGetKeyInfo(out SpecificKeyInfo info, List<KeyInfo> keyList, global::System.ReadOnlySpan<char> keyName)
	{
		UnsafeHelpers.SkipParamInit<SpecificKeyInfo>(out info);
		for (int i = 0; i < keyList.Count; i++)
		{
			if (keyList[i].Matches(keyName, out var keyIndex, out var isDev))
			{
				info = new SpecificKeyInfo(keyList[i], keyIndex, isDev);
				return true;
			}
		}
		return false;
	}
}
