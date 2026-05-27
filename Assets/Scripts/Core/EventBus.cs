using System;
using System.Collections.Generic;

namespace IdleHeroFortress.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> EventTable = new();

        public static void Subscribe<T>(Action<T> listener)
        {
            Type eventType = typeof(T);

            if (EventTable.TryGetValue(eventType, out Delegate existingDelegate))
            {
                EventTable[eventType] = Delegate.Combine(existingDelegate, listener);
            }
            else
            {
                EventTable[eventType] = listener;
            }
        }

        public static void Unsubscribe<T>(Action<T> listener)
        {
            Type eventType = typeof(T);

            if (!EventTable.TryGetValue(eventType, out Delegate existingDelegate))
                return;

            Delegate currentDelegate = Delegate.Remove(existingDelegate, listener);

            if (currentDelegate == null)
            {
                EventTable.Remove(eventType);
            }
            else
            {
                EventTable[eventType] = currentDelegate;
            }
        }

        public static void Publish<T>(T eventData)
        {
            Type eventType = typeof(T);

            if (!EventTable.TryGetValue(eventType, out Delegate existingDelegate))
                return;

            if (existingDelegate is Action<T> callback)
            {
                callback.Invoke(eventData);
            }
        }

        public static void Clear()
        {
            EventTable.Clear();
        }
    }
}