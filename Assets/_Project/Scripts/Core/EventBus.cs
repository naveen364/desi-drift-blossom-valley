using System;
using System.Collections.Generic;

namespace DesiDrift.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>();
                _subscribers[type] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (_subscribers.TryGetValue(typeof(T), out var list)) list.Remove(handler);
        }

        public static void Publish<T>(T evt)
        {
            if (!_subscribers.TryGetValue(typeof(T), out var list)) return;
            var copy = new List<Delegate>(list);
            foreach (var d in copy) ((Action<T>)d)?.Invoke(evt);
        }

        public static void Clear() => _subscribers.Clear();
    }

    public readonly struct CoinsChangedEvent { public readonly int NewBalance; public readonly int Delta; public CoinsChangedEvent(int n, int d) { NewBalance = n; Delta = d; } }
    public readonly struct TokensChangedEvent { public readonly int NewBalance; public readonly int Delta; public TokensChangedEvent(int n, int d) { NewBalance = n; Delta = d; } }
    public readonly struct XpChangedEvent { public readonly int Level; public readonly int Xp; public readonly int XpForNextLevel; public XpChangedEvent(int l, int x, int n) { Level = l; Xp = x; XpForNextLevel = n; } }
    public readonly struct GameStateChangedEvent { public readonly GameState From; public readonly GameState To; public GameStateChangedEvent(GameState f, GameState t) { From = f; To = t; } }
    public readonly struct CarUnlockedEvent { public readonly string CarId; public CarUnlockedEvent(string id) { CarId = id; } }
}
