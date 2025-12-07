namespace LibHac.Fs.Save;

public interface IExclusiveObject
{
	long GetId();

	IExclusiveObject GetNext();

	void SetId(long id);

	void SetNext(IExclusiveObject nextObject);

	OpenMode GetMode();

	bool IsFile();

	Result NotifyDelete(long id, bool isFile);

	void NotifyFileSystemDestructed();
}
