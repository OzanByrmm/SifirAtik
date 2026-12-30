using System;

namespace SifirAtik.Contracts
{
    public enum HoldMode { Slow, Pause }

    /// <summary>Oyunun tek saati. Bütün sistemler günü ve dakikayı buradan okur.</summary>
    public interface ISimulationClock
    {
        int Day { get; }
        /// <summary>Gece yarısını geçince de artar: 1500 = ertesi gün 01:00.</summary>
        int Minute { get; }
        /// <summary>Şu anki etkin hız: 0, 1, 2, 4 ya da 8.</summary>
        float Speed { get; }
        void SetSpeed(float speed);
        /// <summary>Kritik olay zamanı durdurur ya da 1x'e indirir; Release edince önceki hız geri gelir.</summary>
        void Hold(string owner, HoldMode mode);
        void Release(string owner);
    }

    /// <summary>Her oyun dakikasında bir kez çalışan sistem.</summary>
    public interface ISimSystem { string Id { get; } int Order { get; } void Tick(int day, int minute); void DayStart(int day); }

    /// <summary>Kendi durumunu kayda yazan sistem.</summary>
    public interface ISnapshot { string Key { get; } string Capture(); void Restore(string json); void ResetState(); }

    public interface IEventBus
    {
        void Subscribe<T>(Action<T> handler) where T : struct;
        void Unsubscribe<T>(Action<T> handler) where T : struct;
        void Publish<T>(T message) where T : struct;
    }

    [Flags] public enum ActionKind { None = 0, Spend = 1, Organize = 2, Travel = 4, Build = 8, Research = 16, All = 31 }

    /// <summary>Olay, tatil ve bütçe kilitlerinin tek kapısı.</summary>
    public interface IActionGate
    {
        bool CanRun(ActionKind kind, out string reason);
        void Lock(string owner, ActionKind kinds, string reason);
        void Unlock(string owner);
    }

    public interface IOdorField { float Get(int zone); void Add(int zone, float amount); }
}
