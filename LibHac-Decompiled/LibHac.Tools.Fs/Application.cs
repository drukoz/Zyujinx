using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Ncm;
using LibHac.Ns;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Fs;

public class Application
{
	[field: CompilerGenerated]
	public Title Main
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public Title Patch
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public List<Title> AddOnContent
	{
		[CompilerGenerated]
		get;
	} = new List<Title>();


	[field: CompilerGenerated]
	public ulong TitleId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public TitleVersion Version
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public BlitStruct<ApplicationControlProperty> Nacp
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	} = new BlitStruct<ApplicationControlProperty>(1);


	[field: CompilerGenerated]
	public string Name
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public string DisplayVersion
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public void AddTitle(Title title)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if (TitleId != 0L && title.Metadata.ApplicationTitleId != TitleId)
		{
			throw new InvalidDataException("Title IDs do not match");
		}
		TitleId = title.Metadata.ApplicationTitleId;
		switch (title.Metadata.Type)
		{
		case ContentMetaType.Application:
			Main = title;
			break;
		case ContentMetaType.Patch:
			Patch = title;
			break;
		case ContentMetaType.AddOnContent:
			AddOnContent.Add(title);
			break;
		}
		UpdateInfo();
	}

	private void UpdateInfo()
	{
		BlitStruct<ApplicationControlProperty> control;
		if (Patch != null)
		{
			Name = Patch.Name;
			Version = Patch.Version;
			control = Patch.Control;
			DisplayVersion = ((object)control.Value.DisplayVersionString).ToString();
			Nacp = Patch.Control;
		}
		else if (Main != null)
		{
			Name = Main.Name;
			Version = Main.Version;
			control = Main.Control;
			DisplayVersion = ((object)control.Value.DisplayVersionString).ToString();
			Nacp = Main.Control;
		}
		else
		{
			Name = "";
			DisplayVersion = "";
		}
	}
}
