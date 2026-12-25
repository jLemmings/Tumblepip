using System.IO;
using System.Linq;
using System.Text;

namespace Tumblepip.Net
{
    /// <summary>What a host tells phones that search for games.</summary>
    public sealed class Advert
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("TUMBLEPIP");

        public Advert(string hostName, int players)
        {
            HostName = hostName;
            Players = players;
        }

        public string HostName { get; }
        public int Players { get; }

        public static byte[] Question => Magic.Append(Lan.Version).ToArray();

        public static bool IsQuestion(byte[] data) => data.SequenceEqual(Question);

        public byte[] Write(int port)
        {
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write(Question);
            w.Write((ushort)port);
            w.Write((byte)Players);
            w.Write(HostName);
            return stream.ToArray();
        }

        /// <summary>Anything on the network can send data here, so nothing is taken for granted.</summary>
        public static bool TryRead(byte[] data, out Advert advert, out int port)
        {
            advert = null;
            port = 0;
            var question = Question;
            if (data.Length <= question.Length || data.Length > 200
                || !data.Take(question.Length).SequenceEqual(question)) return false;
            try
            {
                var r = new BinaryReader(new MemoryStream(data));
                r.ReadBytes(question.Length);
                port = r.ReadUInt16();
                var players = r.ReadByte();
                advert = new Advert(PlayerName.Clean(r.ReadString()), players);
                return port > 0;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
