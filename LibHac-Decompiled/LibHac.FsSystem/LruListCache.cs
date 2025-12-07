using System;
using System.Collections.Generic;
using LibHac.Diag;

namespace LibHac.FsSystem;

/// <summary>
/// Represents a list of key/value pairs that are ordered by when they were last accessed.
/// </summary>
/// <typeparam name="TKey">The type of the keys in the list.</typeparam>
/// <typeparam name="TValue">The type of the values in the list.</typeparam>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class LruListCache<TKey, TValue> where TKey : IEquatable<TKey>
{
	public struct Node
	{
		public TKey Key;

		public TValue Value;

		public Node(TValue value)
		{
			Key = default(TKey);
			Value = value;
		}
	}

	private LinkedList<Node> _list;

	public LruListCache()
	{
		_list = (LinkedList<Node>)(object)new LinkedList<LruListCache<Node, _003F>.Node>();
	}

	public bool FindValueAndUpdateMru(out TValue value, TKey key)
	{
		for (LinkedListNode<Node> val = ((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).First; val != null; val = ((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)val).Next)
		{
			if (((IEquatable<TKey>)((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)val).ValueRef.Key).Equals(key))
			{
				value = ((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)val).ValueRef.Value;
				((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Remove((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)val);
				((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).AddFirst((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)val);
				return true;
			}
		}
		value = default(TValue);
		return false;
	}

	public LinkedListNode<Node> PopLruNode()
	{
		Abort.DoAbortUnless(((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Count != 0);
		LinkedListNode<Node> last = ((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Last;
		((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).RemoveLast();
		return last;
	}

	public void PushMruNode(LinkedListNode<Node> node, TKey key)
	{
		((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)node).ValueRef.Key = key;
		((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).AddFirst((LinkedListNode<LruListCache<Node, _003F>.Node>)(object)node);
	}

	public void DeleteAllNodes()
	{
		((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Clear();
	}

	public int GetSize()
	{
		return ((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Count;
	}

	public bool IsEmpty()
	{
		return ((LinkedList<LruListCache<Node, _003F>.Node>)(object)_list).Count == 0;
	}
}
