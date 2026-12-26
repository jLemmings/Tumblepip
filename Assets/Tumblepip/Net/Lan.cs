using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Tumblepip.Net
{
    public static class Lan
    {
        public const int GamePort = 47872;
        public const int SearchPort = 47871;

        /// <summary>Raise it when the messages, snapshots or rules change. Also used for saved games.</summary>
        public const byte Version = 2;

        /// <summary>Addresses of this device that others on the network can reach.</summary>
        public static List<IPAddress> OwnAddresses()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                    .Select(a => a.Address)
                    .Where(IsPrivate)
                    // Home networks mostly use 192.168; the others are often virtual.
                    .OrderByDescending(a => a.GetAddressBytes()[0] == 192)
                    .ToList();
            }
            catch (NetworkInformationException)
            {
                return new List<IPAddress>();
            }
        }

        public static bool IsPrivate(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] < 32) || (b[0] == 192 && b[1] == 168);
        }

        /// <summary>Reads "192.168.1.20" or "192.168.1.20:47872".</summary>
        public static bool TryParseAddress(string text, out IPEndPoint endPoint)
        {
            endPoint = null;
            var parts = (text ?? "").Trim().Split(':');
            var port = GamePort;
            if (parts.Length > 2 || parts[0].Split('.').Length != 4
                || !IPAddress.TryParse(parts[0], out var address)) return false;
            if (parts.Length == 2 && (!int.TryParse(parts[1], out port) || port < 1 || port > 65535)) return false;
            endPoint = new IPEndPoint(address, port);
            return true;
        }

        /// <summary>Returns null if nobody answers in time.</summary>
        public static async Task<Connection> Connect(IPEndPoint endPoint, int timeoutMilliseconds = 5000)
        {
            var client = new TcpClient(AddressFamily.InterNetwork);
            var connecting = client.ConnectAsync(endPoint.Address, endPoint.Port);
            await Task.WhenAny(connecting, Task.Delay(timeoutMilliseconds)).ConfigureAwait(false);
            if (connecting.Status == TaskStatus.RanToCompletion) return new Connection(client);
            // Closing makes a pending attempt fail; look at the error so it isn't reported.
            _ = connecting.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            client.Close();
            return null;
        }
    }
}
