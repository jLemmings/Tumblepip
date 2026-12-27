using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Tumblepip.Net
{
    /// <summary>Accepts players and answers phones that search for games.</summary>
    public sealed class LanHost : IDisposable
    {
        /// <summary>
        /// More than enough for three guests who connect again. Each one costs
        /// two threads.
        /// </summary>
        private const int MaxConnections = 16;

        private readonly TcpListener _listener;
        private readonly UdpClient _search;
        private readonly ConcurrentQueue<Connection> _joined = new ConcurrentQueue<Connection>();
        private volatile Advert _advert;
        private volatile bool _disposed;

        /// <param name="gamePort">0 picks a free one.</param>
        /// <param name="searchPort">0 picks a free one.</param>
        public LanHost(int gamePort = Lan.GamePort, int searchPort = Lan.SearchPort)
        {
            _listener = Listen(gamePort);
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            Start(AcceptLoop);
            try
            {
                _search = new UdpClient(new IPEndPoint(IPAddress.Any, searchPort));
                SearchPort = ((IPEndPoint)_search.Client.LocalEndPoint).Port;
                Start(AnswerLoop);
            }
            catch (SocketException)
            {
                // Something else uses the port. Joining by address still works.
            }
        }

        public int Port { get; }

        /// <summary>0 if this host can't be found by searching.</summary>
        public int SearchPort { get; }

        public bool TryAccept(out Connection connection) => _joined.TryDequeue(out connection);

        /// <summary>What searching phones see. Null hides the game.</summary>
        public void Advertise(Advert advert) => _advert = advert;

        public void Dispose()
        {
            _disposed = true;
            _listener.Stop();
            _search?.Close();
            while (_joined.TryDequeue(out var connection)) connection.Dispose();
        }

        private static TcpListener Listen(int port)
        {
            var listener = new TcpListener(IPAddress.Any, port);
            try
            {
                listener.Start();
            }
            catch (SocketException) when (port != 0)
            {
                listener = new TcpListener(IPAddress.Any, 0);
                listener.Start();
            }
            return listener;
        }

        private static void Start(ThreadStart loop) => new Thread(loop) { IsBackground = true }.Start();

        private void AcceptLoop()
        {
            var open = new List<Connection>();
            while (!_disposed)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    open.RemoveAll(c => c.IsClosed);
                    if (open.Count >= MaxConnections)
                    {
                        client.Close();
                        continue;
                    }
                    var connection = new Connection(client);
                    open.Add(connection);
                    _joined.Enqueue(connection);
                }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException
                    || e is InvalidOperationException)
                {
                    if (!_disposed) Thread.Sleep(100);
                }
            }
        }

        private void AnswerLoop()
        {
            while (!_disposed)
            {
                try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var question = _search.Receive(ref from);
                    var advert = _advert;
                    if (advert == null || !Advert.IsQuestion(question)) continue;
                    var answer = advert.Write(Port);
                    _search.Send(answer, answer.Length, from);
                }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is IOException)
                {
                    if (!_disposed) Thread.Sleep(100);
                }
            }
        }
    }
}
