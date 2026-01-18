using System.Text;

namespace ID3Handler
{
    /// <summary>
    /// Represents an ID3v2 tag (versions 2.2, 2.3, and 2.4)
    /// </summary>
    internal class ID3v2Tag
    {
        private static readonly Encoding Latin1Encoding = Encoding.GetEncoding("iso-8859-1");

        public string? Title { get; set; }
        public string? Artist { get; set; }
        public string? Album { get; set; }
        public string? Year { get; set; }
        public string? Genre { get; set; }
        public string? Comment { get; set; }
        public int? TrackNumber { get; set; }
        public int? TotalTracks { get; set; }
        public byte[]? AlbumArt { get; set; }
        public string? AlbumArtMimeType { get; set; }
        public string? AlbumArtist { get; set; }
        public string? Composer { get; set; }
        public int? DiscNumber { get; set; }
        public int? TotalDiscs { get; set; }
        public string? Lyrics { get; set; }

        public ID3Version Version { get; private set; } = ID3Version.ID3v24;

        /// <summary>
        /// Attempts to read an ID3v2 tag from the beginning of the file
        /// </summary>
        public static ID3v2Tag? Read(BinaryReader reader)
        {
            try
            {
                reader.BaseStream.Position = 0;
                var header = reader.ReadBytes(3);

                if (header[0] != 'I' || header[1] != 'D' || header[2] != '3')
                    return null;

                var majorVersion = reader.ReadByte();
                var minorVersion = reader.ReadByte();
                var flags = reader.ReadByte();
                var sizeBytes = reader.ReadBytes(4);

                var size = ((sizeBytes[0] & 0x7F) << 21) | ((sizeBytes[1] & 0x7F) << 14) |
                           ((sizeBytes[2] & 0x7F) << 7) | (sizeBytes[3] & 0x7F);

                var tag = new ID3v2Tag
                {
                    Version = majorVersion switch
                    {
                        2 => ID3Version.ID3v22,
                        3 => ID3Version.ID3v23,
                        4 => ID3Version.ID3v24,
                        _ => ID3Version.ID3v24
                    }
                };

                var endPosition = reader.BaseStream.Position + size;

                while (reader.BaseStream.Position < endPosition)
                {
                    var frameId = majorVersion == 2
                        ? Encoding.ASCII.GetString(reader.ReadBytes(3))
                        : Encoding.ASCII.GetString(reader.ReadBytes(4));

                    if (frameId[0] == 0) break;

                    var frameSize = majorVersion == 2
                        ? (reader.ReadByte() << 16) | (reader.ReadByte() << 8) | reader.ReadByte()
                        : majorVersion == 4
                            ? ReadSynchsafeInt(reader)
                            : (reader.ReadByte() << 24) | (reader.ReadByte() << 16) | (reader.ReadByte() << 8) | reader.ReadByte();

                    if (majorVersion >= 3)
                        reader.ReadBytes(2);

                    if (frameSize <= 0 || reader.BaseStream.Position + frameSize > endPosition)
                        break;

                    var frameData = reader.ReadBytes(frameSize);
                    tag.ProcessFrame(frameId, frameData, majorVersion);
                }

                return tag;
            }
            catch
            {
                return null;
            }
        }

        private void ProcessFrame(string frameId, byte[] data, int version)
        {
            frameId = version == 2 ? MapV22FrameId(frameId) : frameId;

            switch (frameId)
            {
                case "TIT2":
                    Title = DecodeTextFrame(data);
                    break;
                case "TPE1":
                    Artist = DecodeTextFrame(data);
                    break;
                case "TPE2":
                    AlbumArtist = DecodeTextFrame(data);
                    break;
                case "TALB":
                    Album = DecodeTextFrame(data);
                    break;
                case "TYER":
                case "TDRC":
                    Year = DecodeTextFrame(data);
                    break;
                case "TCON":
                    Genre = DecodeTextFrame(data);
                    break;
                case "TCOM":
                    Composer = DecodeTextFrame(data);
                    break;
                case "COMM":
                    Comment = DecodeCommentFrame(data);
                    break;
                case "TRCK":
                    var track = DecodeTextFrame(data);
                    var trackParts = track?.Split('/');
                    if (trackParts != null && trackParts.Length > 0)
                    {
                        if (int.TryParse(trackParts[0], out var trackNum))
                            TrackNumber = trackNum;
                        if (trackParts.Length > 1 && int.TryParse(trackParts[1], out var totalTracks))
                            TotalTracks = totalTracks;
                    }
                    break;
                case "TPOS":
                    var disc = DecodeTextFrame(data);
                    var discParts = disc?.Split('/');
                    if (discParts != null && discParts.Length > 0)
                    {
                        if (int.TryParse(discParts[0], out var discNum))
                            DiscNumber = discNum;
                        if (discParts.Length > 1 && int.TryParse(discParts[1], out var totalDiscs))
                            TotalDiscs = totalDiscs;
                    }
                    break;
                case "APIC":
                    DecodeApicFrame(data);
                    break;
                case "USLT":
                    Lyrics = DecodeLyricsFrame(data);
                    break;
            }
        }

        private static string MapV22FrameId(string v22Id)
        {
            return v22Id switch
            {
                "TT2" => "TIT2",
                "TP1" => "TPE1",
                "TP2" => "TPE2",
                "TAL" => "TALB",
                "TYE" => "TYER",
                "TCO" => "TCON",
                "TCM" => "TCOM",
                "COM" => "COMM",
                "TRK" => "TRCK",
                "TPA" => "TPOS",
                "PIC" => "APIC",
                "ULT" => "USLT",
                _ => v22Id
            };
        }

        private static string? DecodeTextFrame(byte[] data)
        {
            if (data.Length < 2) return null;
            var encoding = (TextEncoding)data[0];
            return DecodeString(data, 1, data.Length - 1, encoding);
        }

        private static string? DecodeCommentFrame(byte[] data)
        {
            if (data.Length < 4) return null;
            var encoding = (TextEncoding)data[0];
            var pos = 4;
            while (pos < data.Length && data[pos] != 0) pos++;
            pos++;
            if (pos >= data.Length) return null;
            return DecodeString(data, pos, data.Length - pos, encoding);
        }

        private static string? DecodeLyricsFrame(byte[] data)
        {
            if (data.Length < 4) return null;
            var encoding = (TextEncoding)data[0];
            var pos = 4;
            while (pos < data.Length && data[pos] != 0) pos++;
            pos++;
            if (pos >= data.Length) return null;
            return DecodeString(data, pos, data.Length - pos, encoding);
        }

        private void DecodeApicFrame(byte[] data)
        {
            if (data.Length < 2) return;
            var pos = 1;
            var mimeStart = pos;
            while (pos < data.Length && data[pos] != 0) pos++;
            AlbumArtMimeType = Encoding.ASCII.GetString(data, mimeStart, pos - mimeStart);
            pos++;
            if (pos >= data.Length) return;
            pos++;
            while (pos < data.Length && data[pos] != 0) pos++;
            pos++;
            if (pos < data.Length)
            {
                AlbumArt = new byte[data.Length - pos];
                Array.Copy(data, pos, AlbumArt, 0, AlbumArt.Length);
            }
        }

        /// <summary>
        /// Writes an ID3v2.4 tag to the beginning of the file
        /// </summary>
        public void Write(BinaryWriter writer)
        {
            using var frameStream = new MemoryStream();
            using var frameWriter = new BinaryWriter(frameStream);

            WriteTextFrame(frameWriter, "TIT2", Title);
            WriteTextFrame(frameWriter, "TPE1", Artist);
            WriteTextFrame(frameWriter, "TPE2", AlbumArtist);
            WriteTextFrame(frameWriter, "TALB", Album);
            WriteTextFrame(frameWriter, "TDRC", Year);
            WriteTextFrame(frameWriter, "TCON", Genre);
            WriteTextFrame(frameWriter, "TCOM", Composer);

            if (!string.IsNullOrEmpty(Comment))
                WriteCommentFrame(frameWriter, Comment);

            if (TrackNumber.HasValue || TotalTracks.HasValue)
            {
                var trackText = TotalTracks.HasValue
                    ? $"{TrackNumber ?? 0}/{TotalTracks}"
                    : TrackNumber.ToString();
                WriteTextFrame(frameWriter, "TRCK", trackText);
            }

            if (DiscNumber.HasValue || TotalDiscs.HasValue)
            {
                var discText = TotalDiscs.HasValue
                    ? $"{DiscNumber ?? 0}/{TotalDiscs}"
                    : DiscNumber.ToString();
                WriteTextFrame(frameWriter, "TPOS", discText);
            }

            if (AlbumArt != null)
                WriteApicFrame(frameWriter, AlbumArt, AlbumArtMimeType ?? "image/jpeg");

            if (!string.IsNullOrEmpty(Lyrics))
                WriteLyricsFrame(frameWriter, Lyrics);

            var frameData = frameStream.ToArray();

            // Write header
            writer.Write(Encoding.ASCII.GetBytes("ID3"));
            writer.Write((byte)4); // Version
            writer.Write((byte)0); // Revision
            writer.Write((byte)0); // Flags
            WriteSynchsafeInt(writer, frameData.Length);
            writer.Write(frameData);
        }

        private static void WriteTextFrame(BinaryWriter writer, string frameId, string? text)
        {
            if (string.IsNullOrEmpty(text)) return;
            writer.Write(Encoding.ASCII.GetBytes(frameId));
            var textBytes = Encoding.UTF8.GetBytes(text);
            WriteSynchsafeInt(writer, textBytes.Length + 1);
            writer.Write((short)0);
            writer.Write((byte)TextEncoding.UTF8);
            writer.Write(textBytes);
        }

        private static void WriteCommentFrame(BinaryWriter writer, string comment)
        {
            writer.Write(Encoding.ASCII.GetBytes("COMM"));
            var textBytes = Encoding.UTF8.GetBytes(comment);
            WriteSynchsafeInt(writer, textBytes.Length + 5);
            writer.Write((short)0);
            writer.Write((byte)TextEncoding.UTF8);
            writer.Write(Encoding.ASCII.GetBytes("eng"));
            writer.Write((byte)0);
            writer.Write(textBytes);
        }

        private static void WriteLyricsFrame(BinaryWriter writer, string lyrics)
        {
            writer.Write(Encoding.ASCII.GetBytes("USLT"));
            var textBytes = Encoding.UTF8.GetBytes(lyrics);
            WriteSynchsafeInt(writer, textBytes.Length + 5);
            writer.Write((short)0);
            writer.Write((byte)TextEncoding.UTF8);
            writer.Write(Encoding.ASCII.GetBytes("eng"));
            writer.Write((byte)0);
            writer.Write(textBytes);
        }

        private static void WriteApicFrame(BinaryWriter writer, byte[] imageData, string mimeType)
        {
            writer.Write(Encoding.ASCII.GetBytes("APIC"));
            var mimeBytes = Encoding.ASCII.GetBytes(mimeType);
            WriteSynchsafeInt(writer, mimeBytes.Length + imageData.Length + 4);
            writer.Write((short)0);
            writer.Write((byte)TextEncoding.UTF8);
            writer.Write(mimeBytes);
            writer.Write((byte)0);
            writer.Write((byte)3);
            writer.Write((byte)0);
            writer.Write(imageData);
        }

        private static string? DecodeString(byte[] data, int offset, int length, TextEncoding encoding)
        {
            if (length <= 0) return null;
            return encoding switch
            {
                TextEncoding.Latin1 => Latin1Encoding.GetString(data, offset, length).TrimEnd('\0'),
                TextEncoding.UTF16 => DecodeUTF16(data, offset, length),
                TextEncoding.UTF16BE => DecodeUTF16BE(data, offset, length),
                TextEncoding.UTF8 => Encoding.UTF8.GetString(data, offset, length).TrimEnd('\0'),
                _ => Latin1Encoding.GetString(data, offset, length).TrimEnd('\0')
            };
        }

        private static string DecodeUTF16(byte[] data, int offset, int length)
        {
            if (length >= 2 && data[offset] == 0xFF && data[offset + 1] == 0xFE)
            {
                offset += 2;
                length -= 2;
            }
            else if (length >= 2 && data[offset] == 0xFE && data[offset + 1] == 0xFF)
            {
                offset += 2;
                length -= 2;
                return Encoding.BigEndianUnicode.GetString(data, offset, length).TrimEnd('\0');
            }
            if (length <= 0) return string.Empty;
            return Encoding.Unicode.GetString(data, offset, length).TrimEnd('\0');
        }

        private static string DecodeUTF16BE(byte[] data, int offset, int length)
        {
            if (length >= 2 && data[offset] == 0xFE && data[offset + 1] == 0xFF)
            {
                offset += 2;
                length -= 2;
            }
            else if (length >= 2 && data[offset] == 0xFF && data[offset + 1] == 0xFE)
            {
                offset += 2;
                length -= 2;
                return Encoding.Unicode.GetString(data, offset, length).TrimEnd('\0');
            }
            if (length <= 0) return string.Empty;
            return Encoding.BigEndianUnicode.GetString(data, offset, length).TrimEnd('\0');
        }

        private static int ReadSynchsafeInt(BinaryReader reader)
        {
            var bytes = reader.ReadBytes(4);
            return ((bytes[0] & 0x7F) << 21) | ((bytes[1] & 0x7F) << 14) |
                   ((bytes[2] & 0x7F) << 7) | (bytes[3] & 0x7F);
        }

        private static void WriteSynchsafeInt(BinaryWriter writer, int value)
        {
            writer.Write((byte)((value >> 21) & 0x7F));
            writer.Write((byte)((value >> 14) & 0x7F));
            writer.Write((byte)((value >> 7) & 0x7F));
            writer.Write((byte)(value & 0x7F));
        }

        private enum TextEncoding
        {
            Latin1 = 0,
            UTF16 = 1,
            UTF16BE = 2,
            UTF8 = 3
        }
    }
}