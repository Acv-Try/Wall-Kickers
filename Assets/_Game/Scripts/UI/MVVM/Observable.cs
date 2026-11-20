using System;
using System.Collections.Generic;

/// <summary>
/// A value that tells subscribers when it changes. View models expose these,
/// views bind to them. Setting an equal value does not notify.
/// </summary>
public sealed class Observable<T>
{
    private T value;

    public event Action<T> Changed;

    public Observable(T initial = default)
    {
        value = initial;
    }

    public T Value
    {
        get => value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(this.value, value)) return;
            this.value = value;
            Changed?.Invoke(value);
        }
    }

    /// <summary>Subscribes and immediately delivers the current value.</summary>
    public void Bind(Action<T> handler)
    {
        Changed += handler;
        handler(value);
    }

    public void Unbind(Action<T> handler) => Changed -= handler;
}
