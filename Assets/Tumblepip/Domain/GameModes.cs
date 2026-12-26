using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tumblepip.Domain
{
    /// <summary>What Territory, Countdown, Orders and Blueprint add to the rules.</summary>
    public sealed partial class Game
    {
        /// <summary>Extra dice after an order that wasn't done in time.</summary>
        public const int Penalty = 3;

        private const int PenaltyTicks = 15;

        private readonly List<Goal> _goals = new List<Goal>();

        /// <summary>For each cell the owner's ID + 1, or 0. Empty in other modes.</summary>
        private byte[] _owners = Array.Empty<byte>();
        private int _clock;
        private int _extraDice;

        /// <summary>Null except in <see cref="GameMode.Orders"/>.</summary>
        public Order? Order { get; private set; }
        public int OrdersDone { get; private set; }
        public int OrdersMissed { get; private set; }

        /// <summary>Empty except in <see cref="GameMode.Blueprint"/>.</summary>
        public IReadOnlyList<Goal> Goals => _goals;

        /// <summary>Who the cell belongs to in <see cref="GameMode.Territory"/>, or -1.</summary>
        public int OwnerOf(int x, int y)
        {
            var cell = (y * Config.Width) + x;
            return cell < _owners.Length ? _owners[cell] - 1 : -1;
        }

        /// <summary>What decides who wins: cells in <see cref="GameMode.Territory"/>, otherwise points.</summary>
        public int ScoreOf(Player p) =>
            Config.Mode == GameMode.Territory ? _owners.Count(o => o == p.Id + 1) : p.Score;

        public bool IsReached(Goal goal) =>
            DieAt(goal.X, goal.Y) is Die d && d.Phase == DiePhase.Solid && d.Top == goal.Number;

        /// <summary>A board where the dice have to end up on the goals.</summary>
        public static Game FromBlueprint(int width, int height, IEnumerable<Die> dice, Player player, IEnumerable<Goal> goals)
        {
            var game = FromBoard(dice, new[] { player },
                new GameConfig { Mode = GameMode.Blueprint, Width = width, Height = height, SpawnTicks = 0 });
            game._goals.AddRange(goals);
            return game;
        }

        private void StartMode()
        {
            if (Config.Mode == GameMode.Territory) _owners = new byte[Config.Width * Config.Height];
            if (Config.Mode == GameMode.Countdown) _clock = GameConfig.CountdownTicks;
            if (Config.Mode == GameMode.Orders) NextOrder();
        }

        private void AdvanceMode()
        {
            if (Config.Mode == GameMode.Countdown) _clock--;
            if (!(Order is Order order)) return;
            Order = order.With(order.Sunk, order.TicksLeft - 1);
            if (order.TicksLeft > 1) return;
            OrdersMissed++;
            _extraDice += Penalty;
            _spawnIn = Math.Min(_spawnIn, PenaltyTicks);
            NextOrder();
        }

        /// <summary>Returns the seconds that the match adds to the clock.</summary>
        private int ApplyMatch(Player by, int number, List<Die> matched, int chain)
        {
            switch (Config.Mode)
            {
                case GameMode.Territory when by != null:
                    foreach (var d in matched)
                    {
                        Claim(d.X, d.Y, by);
                        if (chain == 1) continue;
                        foreach (var dir in Directions.All) Claim(d.X + dir.Dx(), d.Y + dir.Dy(), by);
                    }
                    return 0;
                case GameMode.Countdown:
                    // Worth less at higher levels, so that every game ends.
                    var seconds = Math.Max(1, (6 + (matched.Count * 2) + ((chain - 1) * 4)) * 10 / (9 + Level));
                    _clock = Math.Min(GameConfig.CountdownTicks, _clock + (seconds * GameConfig.TicksPerSecond));
                    return seconds;
                case GameMode.Orders when Order is Order order && number == order.Number:
                    Order = order.With(Math.Min(order.Count, order.Sunk + matched.Count), order.TicksLeft);
                    if (Order.Value.Sunk < order.Count) return 0;
                    if (by != null) by.Score += order.Bonus;
                    OrdersDone++;
                    NextOrder();
                    return 0;
                default:
                    return 0;
            }
        }

        private void Claim(int x, int y, Player by)
        {
            if (InBounds(x, y)) _owners[(y * Config.Width) + x] = (byte)(by.Id + 1);
        }

        /// <summary>Small numbers first, then more dice in less time.</summary>
        private void NextOrder()
        {
            var number = 2 + _random.Next(Math.Min(5, 2 + (OrdersDone / 2)));
            var count = number + _random.Next(1 + Math.Min(4, OrdersDone / 2)) + Math.Max(0, _players.Count - 1);
            var seconds = Math.Max(20, 45 - (OrdersDone * 2)) + (count * 3);
            Order = new Order(number, count, 0, seconds * GameConfig.TicksPerSecond, seconds * GameConfig.TicksPerSecond);
        }

        private void WriteMode(BinaryWriter w)
        {
            switch (Config.Mode)
            {
                case GameMode.Territory:
                    w.Write(_owners);
                    break;
                case GameMode.Countdown:
                    w.Write((ushort)_clock);
                    break;
                case GameMode.Orders:
                    Order.Value.Write(w);
                    w.Write(OrdersDone);
                    w.Write(OrdersMissed);
                    w.Write(_extraDice);
                    break;
                case GameMode.Blueprint:
                    w.Write((byte)_goals.Count);
                    foreach (var goal in _goals) goal.Write(w);
                    break;
            }
        }

        private void ReadMode(BinaryReader r)
        {
            switch (Config.Mode)
            {
                case GameMode.Territory:
                    _owners = r.ReadBytes(Config.Width * Config.Height);
                    if (_owners.Length < Config.Width * Config.Height) throw new EndOfStreamException();
                    break;
                case GameMode.Countdown:
                    _clock = r.ReadUInt16();
                    break;
                case GameMode.Orders:
                    Order = Domain.Order.Read(r);
                    OrdersDone = r.ReadInt32();
                    OrdersMissed = r.ReadInt32();
                    _extraDice = r.ReadInt32();
                    break;
                case GameMode.Blueprint:
                    for (var n = r.ReadByte(); n > 0; n--) _goals.Add(Goal.Read(r));
                    break;
            }
        }
    }
}
