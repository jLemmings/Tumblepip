using System;
using System.Collections.Generic;
using Tumblepip.Domain;

namespace Tumblepip.Session
{
    public enum SessionPhase
    {
        /// <summary>Waiting for the host to accept us.</summary>
        Joining,
        Lobby,
        Playing,
        Over,

        /// <summary>The session ended; <see cref="MatchSession.ClosedBecause"/> says why.</summary>
        Closed,
    }

    public enum CloseReason : byte
    {
        None,
        HostLeft,
        ConnectionLost,
        GameFull,
        AlreadyPlaying,
        DifferentVersion,
    }

    public readonly struct Seat
    {
        public Seat(int id, string name, bool isAway = false, Look look = default)
        {
            Id = id;
            Name = name;
            IsAway = isAway;
            Look = look;
        }

        public int Id { get; }
        public string Name { get; }

        /// <summary>Lost the connection and may still come back.</summary>
        public bool IsAway { get; }
        public Look Look { get; }
    }

    /// <summary>
    /// A game as the screens see it, no matter whether it runs on this phone
    /// or on the host's.
    /// </summary>
    public abstract class MatchSession : IDisposable
    {
        /// <summary>Null until the first game starts.</summary>
        public Game Game { get; protected set; }
        public SessionPhase Phase { get; protected set; }
        public CloseReason ClosedBecause { get; protected set; }
        public bool IsPaused { get; protected set; }

        /// <summary>The connection to the host is gone and we are trying to get it back.</summary>
        public bool IsReconnecting { get; protected set; }
        public GameMode Mode { get; protected set; }
        public int LocalPlayerId { get; protected set; }
        public abstract IReadOnlyList<Seat> Seats { get; }

        /// <summary>How far we are from the current tick to the next, 0 to 1.</summary>
        public float Fraction { get; protected set; }

        public event Action<DiceMatched> Matched;

        /// <summary>Call every frame.</summary>
        public abstract void Update(float seconds);
        public abstract void Press(Direction direction);
        public abstract void Release();
        public abstract void Dispose();

        protected void RaiseMatched(DiceMatched match) => Matched?.Invoke(match);
    }
}
