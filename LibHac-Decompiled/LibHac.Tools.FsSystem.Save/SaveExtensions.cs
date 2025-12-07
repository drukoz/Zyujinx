using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace LibHac.Tools.FsSystem.Save;

public static class SaveExtensions
{
	[CompilerGenerated]
	private sealed class _003CDumpChain_003Ed__0 : global::System.Collections.Generic.IEnumerable<ValueTuple<int, int>>, global::System.Collections.IEnumerable, global::System.Collections.Generic.IEnumerator<ValueTuple<int, int>>, global::System.Collections.IEnumerator, global::System.IDisposable
	{
		private int _003C_003E1__state;

		private ValueTuple<int, int> _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private AllocationTable table;

		public AllocationTable _003C_003E3__table;

		private int startBlock;

		public int _003C_003E3__startBlock;

		private AllocationTableIterator _003Citerator_003E5__2;

		ValueTuple<int, int> global::System.Collections.Generic.IEnumerator<ValueTuple<int, int>>.Current
		{
			[DebuggerHidden]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return _003C_003E2__current;
			}
		}

		object global::System.Collections.IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CDumpChain_003Ed__0(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void global::System.IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			int num = _003C_003E1__state;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				if (!_003Citerator_003E5__2.MoveNext())
				{
					return false;
				}
			}
			else
			{
				_003C_003E1__state = -1;
				_003Citerator_003E5__2 = new AllocationTableIterator(table, startBlock);
			}
			_003C_003E2__current = new ValueTuple<int, int>(_003Citerator_003E5__2.PhysicalBlock, _003Citerator_003E5__2.CurrentSegmentSize);
			_003C_003E1__state = 1;
			return true;
		}

		bool global::System.Collections.IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void global::System.Collections.IEnumerator.Reset()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		global::System.Collections.Generic.IEnumerator<ValueTuple<int, int>> global::System.Collections.Generic.IEnumerable<ValueTuple<int, int>>.GetEnumerator()
		{
			_003CDumpChain_003Ed__0 _003CDumpChain_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CDumpChain_003Ed__ = this;
			}
			else
			{
				_003CDumpChain_003Ed__ = new _003CDumpChain_003Ed__0(0);
			}
			_003CDumpChain_003Ed__.table = _003C_003E3__table;
			_003CDumpChain_003Ed__.startBlock = _003C_003E3__startBlock;
			return _003CDumpChain_003Ed__;
		}

		[DebuggerHidden]
		global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator()
		{
			return (global::System.Collections.IEnumerator)((global::System.Collections.Generic.IEnumerable<ValueTuple<int, int>>)this).GetEnumerator();
		}
	}

	[IteratorStateMachine(typeof(_003CDumpChain_003Ed__0))]
	public static global::System.Collections.Generic.IEnumerable<ValueTuple<int, int>> DumpChain(this AllocationTable table, int startBlock)
	{
		AllocationTableIterator iterator = new AllocationTableIterator(table, startBlock);
		do
		{
			yield return new ValueTuple<int, int>(iterator.PhysicalBlock, iterator.CurrentSegmentSize);
		}
		while (iterator.MoveNext());
	}
}
