using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace LibHac.Common;

public class ProgressBar : global::System.IDisposable, IProgressReport
{
	private const int BlockCount = 20;

	private long _progress;

	private long _total;

	private readonly Timer _timer;

	private bool _isMeasuringSpeed;

	private Stopwatch _watch;

	private long _timedBytes;

	private readonly TimeSpan _animationInterval = TimeSpan.FromSeconds(1.0 / 30.0);

	private const string Animation = "|/-\\";

	private string _currentText = string.Empty;

	private bool _disposed;

	private int _animationIndex;

	[field: CompilerGenerated]
	private StringBuilder LogText
	{
		[CompilerGenerated]
		get;
	} = new StringBuilder();


	public ProgressBar()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected O, but got Unknown
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Expected O, but got Unknown
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected O, but got Unknown
		TimerCallback val = new TimerCallback(TimerHandler);
		_timer = new Timer(val, (object)0, 0, 0);
	}

	public void Report(long value)
	{
		Interlocked.Exchange(ref _progress, value);
	}

	public void ReportAdd(long value)
	{
		Interlocked.Add(ref _progress, value);
		if (_isMeasuringSpeed)
		{
			Interlocked.Add(ref _timedBytes, value);
		}
	}

	public void LogMessage(string message)
	{
		lock (_timer)
		{
			LogText.AppendLine(message);
		}
	}

	public void SetTotal(long value)
	{
		Interlocked.Exchange(ref _total, value);
		Report(0L);
	}

	public void StartNewStopWatch()
	{
		_isMeasuringSpeed = true;
		_timedBytes = 0L;
		_watch = Stopwatch.StartNew();
	}

	public void PauseStopWatch()
	{
		_isMeasuringSpeed = false;
		_watch.Stop();
	}

	public void ResumeStopWatch()
	{
		_isMeasuringSpeed = true;
		if (_watch == null)
		{
			_watch = Stopwatch.StartNew();
		}
		else
		{
			_watch.Start();
		}
	}

	public string GetRateString()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		double num = _timedBytes;
		TimeSpan elapsed = _watch.Elapsed;
		return Utilities.GetBytesReadable((long)(num / ((TimeSpan)(ref elapsed)).TotalSeconds)) + "/s";
	}

	private void TimerHandler(object state)
	{
		lock (_timer)
		{
			if (!_disposed)
			{
				string text = string.Empty;
				string text2 = string.Empty;
				if (_isMeasuringSpeed)
				{
					text2 = " " + GetRateString();
				}
				if (_total > 0)
				{
					double num = ((_total == 0L) ? 0.0 : ((double)_progress / (double)_total));
					int num2 = (int)Math.Min(num * 20.0, 20.0);
					text = $"[{new string('#', num2)}{new string('-', 20 - num2)}] {_progress}/{_total} {num:P1} {"|/-\\"[_animationIndex++ % "|/-\\".Length]}{text2}";
				}
				UpdateText(text);
				ResetTimer();
			}
		}
	}

	private void UpdateText(string text)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		StringBuilder val = new StringBuilder();
		if (LogText.Length > 0)
		{
			val.Append('\r');
			val.Append(' ', _currentText.Length);
			val.Append('\r');
			val.Append(LogText);
			_currentText = string.Empty;
			LogText.Clear();
		}
		int i = 0;
		for (int num = Math.Min(_currentText.Length, text.Length); i < num && text[i] == _currentText[i]; i++)
		{
		}
		val.Append('\b', _currentText.Length - i);
		val.Append(MemoryExtensions.AsSpan(text, i));
		int num2 = _currentText.Length - text.Length;
		if (num2 > 0)
		{
			val.Append(' ', num2);
			val.Append('\b', num2);
		}
		Console.Write((object)val);
		_currentText = text;
	}

	private void ResetTimer()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		_timer.Change(_animationInterval, TimeSpan.FromMilliseconds(-1.0));
	}

	public void Dispose()
	{
		lock (_timer)
		{
			_disposed = true;
			UpdateText(string.Empty);
		}
	}
}
