using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Tumblepip.Net
{
    public sealed class FoundGame
    {
        public FoundGame(IPEndPoint endPoint, Advert advert)
        {
            EndPoint = endPoint;
            Advert = advert;
        }

        public IPEndPoint EndPoint { get; }
        public Advert Advert { get; }
        internal DateTime SeenAt { get; } = DateTime.UtcNow;
    }

    /// <summary>Asks the network for games every second until disposed.</summary>
    public sealed class LanSearch : IDisposable
    {
        private static readonly TimeSpan Forget = TimeSpan.FromSeconds(4);

        /// <summary>Anything on the network can claim to be a game.</summary>
        private const int MaxGames = 32;

        private readonly UdpClient _udp;
        private readonly List<IPEndPoint> _targets;
        private readonly ConcurrentDictionary<string, FoundGame> _found =
            new ConcurrentDictionary<string, FoundGame>();
        private volatile bool _disposed;

        public LanSearch() : this(Broadcasts())
        {
        }

        public LanSearch(IEnumerable<IPEndPoint> targets)
        {
            _targets = targets.ToList();
            _udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
            new Thread(AskLoop) { IsBackground = true }.Start();
            new Thread(ListenLoop) { IsBackground = true }.Start();
        }

        /// <summary>Games that answered in the last few seconds.</summary>
        public List<FoundGame> Games => _found.Values
            .Where(g => DateTime.UtcNow - g.SeenAt < Forget)
            .OrderBy(g => g.Advert.HostName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.EndPoint.ToString(), StringComparer.Ordinal)
            .ToList();

        public void Dispose()
        {
            _disposed = true;
            _udp.Close();
        }

        /// <summary>
        /// Some networks drop the general broadcast address, so this also
        /// tries that of each network, assuming the usual size for homes.
        /// </summary>
        private static IEnumerable<IPEndPoint> Broadcasts()
        {
            yield return new IPEndPoint(IPAddress.Broadcast, Lan.SearchPort);
            foreach (var address in Lan.OwnAddresses())
            {
                var bytes = address.GetAddressBytes();
                bytes[3] = 255;
                yield return new IPEndPoint(new IPAddress(bytes), Lan.SearchPort);
            }
        }

        private void AskLoop()
        {
            var question = Advert.Question;
            while (!_disposed)
            {
                foreach (var target in _targets)
                {
                    try
                    {
                        _udp.Send(question, question.Length, target);
                    }
                    catch (Exception e) when (e is SocketException || e is ObjectDisposedException)
                    {
                        // Without Wi-Fi this fails until it is back.
                    }
                }
                Thread.Sleep(1000);
            }
        }

        private void ListenLoop()
        {
            while (!_disposed)
            {
                try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var data = _udp.Receive(ref from);
                    if (!Advert.TryRead(data, out var advert, out var port)) continue;
                    var endPoint = new IPEndPoint(from.Address, port);
                    foreach (var old in _found.Where(g => DateTime.UtcNow - g.Value.SeenAt >= Forget).ToList())
                        _found.TryRemove(old.Key, out _);
                    if (_found.Count >= MaxGames && !_found.ContainsKey(endPoint.ToString())) continue;
                    _found[endPoint.ToString()] = new FoundGame(endPoint, advert);
                }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException)
                {
                    if (!_disposed) Thread.Sleep(100);
                }
            }
        }
    }
}
