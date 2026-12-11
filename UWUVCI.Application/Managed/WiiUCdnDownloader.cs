using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UWUVCI.Application.Ports;

namespace UWUVCI.Application.Managed
{
    public sealed class WiiUCdnDownloader : IDownloadProvider
    {
        public const string CdnBaseUrl = "http://ccs.cdn.c.shop.nintendowifi.net/ccs/download/";

        private readonly HttpClient _httpClient;

        public WiiUCdnDownloader()
            : this(new HttpClient())
        {
        }

        public WiiUCdnDownloader(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        public void DownloadBase(string titleId, string titleKey, string outputDir)
        {
            DownloadBaseAsync(titleId, titleKey, outputDir).GetAwaiter().GetResult();
        }

        public async Task DownloadBaseAsync(string titleId, string titleKey, string outputDir)
        {
            if (string.IsNullOrWhiteSpace(titleId))
                throw new ArgumentException("Title ID is required.", nameof(titleId));

            var titleDir = Path.Combine(outputDir, titleId);
            Directory.CreateDirectory(titleDir);

            string baseUrl = CdnBaseUrl + titleId + "/";

            byte[] tmdBytes = await GetByteArrayAsync(baseUrl + "tmd").ConfigureAwait(false);
            var tmd = WiiUTmd.Parse(tmdBytes);
            await WriteAllBytesAsync(Path.Combine(titleDir, "title.tmd"), tmdBytes).ConfigureAwait(false);

            byte[] ticketBytes = await GetTicketAsync(baseUrl, titleId, titleKey, tmd).ConfigureAwait(false);
            await WriteAllBytesAsync(Path.Combine(titleDir, "title.tik"), ticketBytes).ConfigureAwait(false);

            for (int i = 0; i < tmd.ContentCount; i++)
            {
                var content = tmd.GetContent(i);
                string cidUpper = content.Id.ToUpperInvariant();

                byte[] app = await GetByteArrayAsync(baseUrl + content.Id).ConfigureAwait(false);
                await WriteAllBytesAsync(Path.Combine(titleDir, cidUpper + ".app"), app).ConfigureAwait(false);

                try
                {
                    byte[] h3 = await GetByteArrayAsync(baseUrl + content.Id + ".h3").ConfigureAwait(false);
                    await WriteAllBytesAsync(Path.Combine(titleDir, cidUpper + ".h3"), h3).ConfigureAwait(false);
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
                {
                }
            }
        }

        private async Task<byte[]> GetTicketAsync(string baseUrl, string titleId, string titleKey, WiiUTmd tmd)
        {
            // GAME / DEMO / DLC titles have no cetk on the CDN; the ticket is generated
            // from the user's (encrypted) title key. Only non-game types fetch the real cetk.
            if (IsGeneratedTicketType(titleId))
            {
                if (string.IsNullOrWhiteSpace(titleKey))
                    throw new InvalidOperationException("A title key is required to generate the ticket for " + titleId + ".");
                return BuildFakeTicket(titleId, titleKey, tmd.TitleVersion);
            }
            return await GetByteArrayAsync(baseUrl + "cetk").ConfigureAwait(false);
        }

        private static bool IsGeneratedTicketType(string titleId)
        {
            if (titleId.Length < 8) return false;
            string type = titleId.Substring(6, 2).ToLowerInvariant();
            return type == "00" || type == "02" || type == "0c";
        }

        private static byte[] BuildFakeTicket(string titleId, string titleKey, ushort titleVersion)
        {
            byte[] ticket = new byte[848];

            // Title ID (8 bytes, big-endian) at 476; title key at 447 (0x1BF); version at 486.
            HexToBytes(titleId).CopyTo(ticket, 476);
            HexToBytes(titleKey).CopyTo(ticket, 0x1BF);
            ticket[486] = (byte)((titleVersion >> 8) & 0xFF);
            ticket[487] = (byte)(titleVersion & 0xFF);
            return ticket;
        }

        private static byte[] HexToBytes(string hex)
        {
            hex = hex.Replace(" ", string.Empty).Trim();
            if (hex.Length % 2 != 0)
                throw new FormatException("Hex string must have an even length.");
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        private async Task<byte[]> GetByteArrayAsync(string url)
        {
            using var response = await _httpClient.GetAsync(url).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        }

        private static async Task WriteAllBytesAsync(string path, byte[] data)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await fs.WriteAsync(data, 0, data.Length).ConfigureAwait(false);
        }
    }

    public sealed class WiiUTmd
    {
        private readonly string _titleId;
        private readonly ushort _titleVersion;
        private readonly ushort _contentCount;
        private readonly List<WiiUContentRecord> _contents;

        private WiiUTmd(string titleId, ushort titleVersion, ushort contentCount, List<WiiUContentRecord> contents)
        {
            _titleId = titleId;
            _titleVersion = titleVersion;
            _contentCount = contentCount;
            _contents = contents;
        }

        public string TitleId => _titleId;
        public ushort TitleVersion => _titleVersion;
        public int ContentCount => _contentCount;

        public WiiUContentRecord GetContent(int index) => _contents[index];

        public static WiiUTmd Parse(byte[] data)
        {
            if (data == null || data.Length < 0x1E4)
                throw new InvalidDataException("TMD is too small.");

            string titleId = ReadHex(data, 0x18C, 8);
            ushort titleVersion = (ushort)((data[0x1DC] << 8) | data[0x1DD]);
            ushort contentCount = (ushort)((data[0x1DE] << 8) | data[0x1DF]);

            const int ContentBase = 0xB04;
            const int ContentRecordSize = 0x30;

            var contents = new List<WiiUContentRecord>(contentCount);
            for (int i = 0; i < contentCount; i++)
            {
                int off = ContentBase + (ContentRecordSize * i);
                string id = ReadHex(data, off, 4);

                // Content record layout (Wii U TMD, 0x30 stride):
                //   id u32 @+0, index u16 @+4, type u16 @+6, size u64 @+8, hash[20] @+0x10.
                ushort index = (ushort)((data[off + 4] << 8) | data[off + 5]);
                ushort type = (ushort)((data[off + 6] << 8) | data[off + 7]);

                byte[] hash = new byte[0x14];
                Buffer.BlockCopy(data, off + 0x10, hash, 0, 0x14);

                contents.Add(new WiiUContentRecord(id, index, type, hash));
            }

            return new WiiUTmd(titleId, titleVersion, contentCount, contents);
        }

        private static string ReadHex(byte[] data, int offset, int length)
        {
            var sb = new StringBuilder(length * 2);
            for (int i = 0; i < length; i++)
                sb.Append(data[offset + i].ToString("x2"));
            return sb.ToString();
        }
    }

    public sealed class WiiUContentRecord
    {
        public WiiUContentRecord(string id, ushort index, ushort type, byte[] hash)
        {
            Id = id;
            Index = index;
            Type = type;
            Hash = hash;
        }

        public string Id { get; }
        public ushort Index { get; }
        public ushort Type { get; }
        public byte[] Hash { get; }
        public bool HasHashTree => (Type & 0x2) != 0;
    }
}
