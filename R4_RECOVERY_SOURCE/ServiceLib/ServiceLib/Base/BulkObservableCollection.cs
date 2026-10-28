using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ServiceLib.Base;

public class BulkObservableCollection<T> : ObservableCollection<T>
{
	private bool _suppressNotification;

	public BulkObservableCollection()
	{
	}

	public BulkObservableCollection(IEnumerable<T> collection)
		: base(collection)
	{
	}

	public BulkObservableCollection(List<T> list)
		: base(list)
	{
	}

	protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
	{
		if (!_suppressNotification)
		{
			base.OnCollectionChanged(e);
		}
	}

	protected override void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		if (!_suppressNotification)
		{
			base.OnPropertyChanged(e);
		}
	}

	public void AddRange(IEnumerable<T>? collection)
	{
		if (collection == null)
		{
			return;
		}
		_suppressNotification = true;
		try
		{
			foreach (T item in collection)
			{
				Add(item);
			}
		}
		finally
		{
			_suppressNotification = false;
			OnPropertyChanged(new PropertyChangedEventArgs("Count"));
			OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
		}
	}

	public bool Replace(T oldItem, T newItem)
	{
		int num = base.Items.IndexOf(oldItem);
		if (num < 0)
		{
			return false;
		}
		base.Items[num] = newItem;
		OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
		OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newItem, oldItem, num));
		return true;
	}

	public void ReplaceRange(IEnumerable<T>? collection)
	{
		_suppressNotification = true;
		try
		{
			base.Items.Clear();
			if (collection == null)
			{
				return;
			}
			foreach (T item in collection)
			{
				base.Items.Add(item);
			}
		}
		finally
		{
			_suppressNotification = false;
			OnPropertyChanged(new PropertyChangedEventArgs("Count"));
			OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
		}
	}
}
