using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Common.Keys;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;
using LibHac.Ncm;
using LibHac.Ns;
using LibHac.Tools.FsSystem;
using LibHac.Tools.FsSystem.NcaUtils;
using LibHac.Tools.FsSystem.Save;
using LibHac.Tools.Ncm;
using LibHac.Util;

namespace LibHac.Tools.Fs;

public class SwitchFs : global::System.IDisposable
{
	[field: CompilerGenerated]
	public KeySet KeySet
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IFileSystem ContentFs
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public IFileSystem SaveFs
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public Dictionary<string, SwitchFsNca> Ncas
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<string, SwitchFsNca>((IEqualityComparer<string>)(object)StringComparer.OrdinalIgnoreCase);


	[field: CompilerGenerated]
	public Dictionary<string, LibHac.Tools.FsSystem.Save.SaveDataFileSystem> Saves
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<string, LibHac.Tools.FsSystem.Save.SaveDataFileSystem>((IEqualityComparer<string>)(object)StringComparer.OrdinalIgnoreCase);


	[field: CompilerGenerated]
	public Dictionary<ulong, Title> Titles
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<ulong, Title>();


	[field: CompilerGenerated]
	public Dictionary<ulong, Application> Applications
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<ulong, Application>();


	public SwitchFs(KeySet keySet, IFileSystem contentFileSystem, IFileSystem saveFileSystem)
	{
		KeySet = keySet;
		ContentFs = contentFileSystem;
		SaveFs = saveFileSystem;
		OpenAllSaves();
		OpenAllNcas();
		ReadTitles();
		ReadControls();
		CreateApplications();
	}

	public static SwitchFs OpenSdCard(KeySet keySet, ref UniqueRef<IAttributeFileSystem> fileSystem)
	{
		ConcatenationFileSystem concatenationFileSystem = new ConcatenationFileSystem(ref fileSystem);
		Path path = new Path();
		try
		{
			PathFunctions.SetUpFixedPath(ref path.Ref(), (global::System.ReadOnlySpan<byte>)new byte[18]
			{
				47, 78, 105, 110, 116, 101, 110, 100, 111, 47,
				67, 111, 110, 116, 101, 110, 116, 115
			}).ThrowIfFailure();
			Path path2 = new Path();
			try
			{
				PathFunctions.SetUpFixedPath(ref path2.Ref(), (global::System.ReadOnlySpan<byte>)new byte[14]
				{
					47, 78, 105, 110, 116, 101, 110, 100, 111, 47,
					115, 97, 118, 101
				}).ThrowIfFailure();
				SubdirectoryFileSystem subdirectoryFileSystem = new SubdirectoryFileSystem(concatenationFileSystem);
				subdirectoryFileSystem.Initialize(ref path).ThrowIfFailure();
				AesXtsFileSystem saveFileSystem = null;
				if (concatenationFileSystem.DirectoryExists("/Nintendo/save"))
				{
					SubdirectoryFileSystem subdirectoryFileSystem2 = new SubdirectoryFileSystem(concatenationFileSystem);
					subdirectoryFileSystem2.Initialize(ref path2).ThrowIfFailure();
					saveFileSystem = new AesXtsFileSystem(subdirectoryFileSystem2, keySet.SdCardEncryptionKeys[0].DataRo.ToArray(), 16384);
				}
				AesXtsFileSystem contentFileSystem = new AesXtsFileSystem(subdirectoryFileSystem, keySet.SdCardEncryptionKeys[1].DataRo.ToArray(), 16384);
				return new SwitchFs(keySet, contentFileSystem, saveFileSystem);
			}
			finally
			{
				path2.Dispose();
			}
		}
		finally
		{
			path.Dispose();
		}
	}

	public static SwitchFs OpenNandPartition(KeySet keySet, ref UniqueRef<IAttributeFileSystem> fileSystem)
	{
		ConcatenationFileSystem concatenationFileSystem = new ConcatenationFileSystem(ref fileSystem);
		SubdirectoryFileSystem subdirectoryFileSystem = null;
		if (concatenationFileSystem.DirectoryExists("/save"))
		{
			Path path = new Path();
			try
			{
				PathFunctions.SetUpFixedPath(ref path.Ref(), (global::System.ReadOnlySpan<byte>)new byte[5] { 47, 115, 97, 118, 101 });
				subdirectoryFileSystem = new SubdirectoryFileSystem(concatenationFileSystem);
				subdirectoryFileSystem.Initialize(ref path).ThrowIfFailure();
			}
			finally
			{
				path.Dispose();
			}
		}
		Path path2 = new Path();
		try
		{
			PathFunctions.SetUpFixedPath(ref path2.Ref(), (global::System.ReadOnlySpan<byte>)new byte[9] { 47, 67, 111, 110, 116, 101, 110, 116, 115 });
			SubdirectoryFileSystem subdirectoryFileSystem2 = new SubdirectoryFileSystem(concatenationFileSystem);
			subdirectoryFileSystem2.Initialize(ref path2).ThrowIfFailure();
			return new SwitchFs(keySet, subdirectoryFileSystem2, subdirectoryFileSystem);
		}
		finally
		{
			path2.Dispose();
		}
	}

	public static SwitchFs OpenNcaDirectory(KeySet keySet, IFileSystem fileSystem)
	{
		return new SwitchFs(keySet, fileSystem, null);
	}

	private void OpenAllNcas()
	{
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = Enumerable.Where<DirectoryEntryEx>(ContentFs.EnumerateEntries("*.nca", SearchOptions.RecurseSubdirectories), (Func<DirectoryEntryEx, bool>)((DirectoryEntryEx x) => x.Type == DirectoryEntryType.File)).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				SwitchFsNca switchFsNca = null;
				try
				{
					using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
					ContentFs.OpenFile(ref uniqueRef.Ref, current.FullPath.ToU8Span(), OpenMode.Read).ThrowIfFailure();
					switchFsNca = new SwitchFsNca(new Nca(KeySet, uniqueRef.Release().AsStorage()));
					switchFsNca.NcaId = GetNcaFilename(current.Name, switchFsNca);
					string text = ((switchFsNca.Nca.Header.ContentType == NcaContentType.Meta) ? ".cnmt.nca" : ".nca");
					switchFsNca.Filename = switchFsNca.NcaId + text;
				}
				catch (MissingKeyException ex)
				{
					if (ex.Name == null)
					{
						Console.WriteLine($"{((global::System.Exception)ex).Message} File:\n{current}");
					}
					else
					{
						string text2 = ((ex.Type == LibHac.Common.Keys.KeyType.Title) ? ("Title key for rights ID " + ex.Name) : ex.Name);
						Console.WriteLine($"{((global::System.Exception)ex).Message}\nKey: {text2}\nFile: {current}");
					}
				}
				catch (global::System.Exception ex2)
				{
					Console.WriteLine(ex2.Message + " File: " + current.FullPath);
				}
				if (switchFsNca != null && switchFsNca.NcaId != null)
				{
					Ncas.Add(switchFsNca.NcaId, switchFsNca);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	private void OpenAllSaves()
	{
		if (SaveFs == null)
		{
			return;
		}
		global::System.Collections.Generic.IEnumerator<DirectoryEntryEx> enumerator = Enumerable.Where<DirectoryEntryEx>(SaveFs.EnumerateEntries(), (Func<DirectoryEntryEx, bool>)((DirectoryEntryEx x) => x.Type == DirectoryEntryType.File)).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				DirectoryEntryEx current = enumerator.Current;
				LibHac.Tools.FsSystem.Save.SaveDataFileSystem saveDataFileSystem = null;
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(current.Name);
				try
				{
					using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
					SaveFs.OpenFile(ref uniqueRef.Ref, current.FullPath.ToU8Span(), OpenMode.Read).ThrowIfFailure();
					saveDataFileSystem = new LibHac.Tools.FsSystem.Save.SaveDataFileSystem(KeySet, uniqueRef.Release().AsStorage(), IntegrityCheckLevel.None, leaveOpen: true);
				}
				catch (global::System.Exception ex)
				{
					Console.WriteLine(ex.Message + " File: " + current.FullPath);
				}
				if (saveDataFileSystem != null && fileNameWithoutExtension != null)
				{
					Saves[fileNameWithoutExtension] = saveDataFileSystem;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	private void ReadTitles()
	{
		global::System.Collections.Generic.IEnumerator<SwitchFsNca> enumerator = Enumerable.Where<SwitchFsNca>((global::System.Collections.Generic.IEnumerable<SwitchFsNca>)Ncas.Values, (Func<SwitchFsNca, bool>)((SwitchFsNca x) => x.Nca.Header.ContentType == NcaContentType.Meta)).GetEnumerator();
		try
		{
			SwitchFsNca switchFsNca = default(SwitchFsNca);
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				SwitchFsNca current = enumerator.Current;
				try
				{
					Title title = new Title();
					IFileSystem fileSystem = current.OpenFileSystem(NcaSectionType.Data, IntegrityCheckLevel.ErrorOnInvalid);
					string fullPath = Enumerable.Single<DirectoryEntryEx>(fileSystem.EnumerateEntries("/", "*.cnmt")).FullPath;
					using UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>);
					fileSystem.OpenFile(ref uniqueRef.Ref, fullPath.ToU8Span(), OpenMode.Read).ThrowIfFailure();
					Cnmt cnmt = new Cnmt(uniqueRef.Release().AsStream());
					title.Id = cnmt.TitleId;
					title.Version = cnmt.TitleVersion;
					title.Metadata = cnmt;
					title.MetaNca = current;
					title.Ncas.Add(current);
					CnmtContentEntry[] contentEntries = cnmt.ContentEntries;
					foreach (CnmtContentEntry obj in contentEntries)
					{
						string text = obj.NcaId.ToHexString();
						if (Ncas.TryGetValue(text, ref switchFsNca))
						{
							title.Ncas.Add(switchFsNca);
						}
						switch (obj.Type)
						{
						case LibHac.Ncm.ContentType.Program:
						case LibHac.Ncm.ContentType.Data:
							title.MainNca = switchFsNca;
							break;
						case LibHac.Ncm.ContentType.Control:
							title.ControlNca = switchFsNca;
							break;
						}
					}
					Titles[title.Id] = title;
				}
				catch (global::System.Exception ex)
				{
					Console.WriteLine(ex.Message + " File: " + current.Filename);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	private void ReadControls()
	{
		global::System.Collections.Generic.IEnumerator<Title> enumerator = Enumerable.Where<Title>((global::System.Collections.Generic.IEnumerable<Title>)Titles.Values, (Func<Title, bool>)((Title x) => x.ControlNca != null)).GetEnumerator();
		try
		{
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				Title current = enumerator.Current;
				IFileSystem fileSystem = current.ControlNca.OpenFileSystem(NcaSectionType.Data, IntegrityCheckLevel.ErrorOnInvalid);
				BlitStruct<ApplicationControlProperty> control;
				using (UniqueRef<IFile> uniqueRef = default(UniqueRef<IFile>))
				{
					fileSystem.OpenFile(ref uniqueRef.Ref, (global::System.ReadOnlySpan<byte>)new byte[13]
					{
						47, 99, 111, 110, 116, 114, 111, 108, 46, 110,
						97, 99, 112
					}, OpenMode.Read).ThrowIfFailure();
					IFile get = uniqueRef.Get;
					long offset = 0L;
					control = current.Control;
					get.Read(out var _, offset, control.ByteSpan).ThrowIfFailure();
				}
				int num = 0;
				bool flag = false;
				control = current.Control;
				ref Array16<ApplicationControlProperty.ApplicationTitle> title = ref control.Value.Title;
				for (int i = 0; i < 16; i++)
				{
					ref ApplicationControlProperty.ApplicationTitle reference = ref _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array16<ApplicationControlProperty.ApplicationTitle>, ApplicationControlProperty.ApplicationTitle>(ref title, i);
					if (!reference.NameString.IsEmpty())
					{
						if (!flag)
						{
							current.Name = ((object)reference.NameString).ToString();
							flag = true;
						}
						current.Languages.Add((ApplicationControlProperty.Language)num);
					}
					num++;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
	}

	private void CreateApplications()
	{
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		global::System.Collections.Generic.IEnumerator<Title> enumerator = Enumerable.Where<Title>((global::System.Collections.Generic.IEnumerable<Title>)Titles.Values, (Func<Title, bool>)((Title x) => (int)x.Metadata.Type >= 128)).GetEnumerator();
		try
		{
			Application application = default(Application);
			while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
			{
				Title current = enumerator.Current;
				ulong applicationTitleId = current.Metadata.ApplicationTitleId;
				if (!Applications.TryGetValue(applicationTitleId, ref application))
				{
					application = new Application();
					Applications.Add(applicationTitleId, application);
				}
				application.AddTitle(current);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator)?.Dispose();
		}
		Enumerator<ulong, Application> enumerator2 = Applications.Values.GetEnumerator();
		try
		{
			while (enumerator2.MoveNext())
			{
				Application current2 = enumerator2.Current;
				SwitchFsNca switchFsNca = current2.Main?.MainNca;
				SwitchFsNca switchFsNca2 = current2.Patch?.MainNca;
				if (switchFsNca != null && switchFsNca2 != null)
				{
					switchFsNca2.BaseNca = switchFsNca.Nca;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator2).Dispose();
		}
	}

	private string GetNcaFilename(string name, SwitchFsNca nca)
	{
		if (nca.Nca.Header.ContentType != NcaContentType.Meta || !name.EndsWith(".cnmt.nca"))
		{
			return Path.GetFileNameWithoutExtension(name);
		}
		return name.Substring(0, name.Length - ".cnmt.nca".Length);
	}

	private void DisposeNcas()
	{
		Ncas.Clear();
		Titles.Clear();
	}

	public void Dispose()
	{
		DisposeNcas();
	}
}
