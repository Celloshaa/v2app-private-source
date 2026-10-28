using System;
using System.Threading;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace ServiceLib.Events;

public sealed class EventChannel<T>
{
	private readonly Signal<T> _signal = new Signal<T>();

	private readonly Lock _gate = new Lock();

	private readonly IObservable<T> _observable;

	public EventChannel()
	{
		_observable = _signal.Synchronize(_gate);
	}

	public IObservable<T> AsObservable()
	{
		return _observable;
	}

	public void Publish(T value)
	{
		using (_gate.EnterScope())
		{
			_signal.OnNext(value);
		}
	}

	public void Publish()
	{
		if (typeof(T) != typeof(RxVoid))
		{
			throw new InvalidOperationException("Publish() without value is only valid for EventChannel<RxVoid>.");
		}
		using (_gate.EnterScope())
		{
			_signal.OnNext((T)(object)RxVoid.Default);
		}
	}
}
