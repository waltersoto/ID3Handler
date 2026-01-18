namespace ID3Handler
{
    /// <summary>
    /// Represents an ID3v1 or ID3v1.1 tag
    /// </summary>
    internal class ID3v1Tag
    {
        private static readonly string[] GenreList = new[]
        {
            "Blues", "Classic Rock", "Country", "Dance", "Disco", "Funk", "Grunge", "Hip-Hop",
            "Jazz", "Metal", "New Age", "Oldies", "Other", "Pop", "R&B", "Rap", "Reggae", "Rock",
            "Techno", "Industrial", "Alternative", "Ska", "Death Metal", "Pranks", "Soundtrack",
            "Euro-Techno", "Ambient", "Trip-Hop", "Vocal", "Jazz+Funk", "Fusion", "Trance",
            "Classical", "Instrumental", "Acid", "House", "Game", "Sound Clip", "Gospel", "Noise",
            "AlternRock", "Bass", "Soul", "Punk", "Space", "Meditative", "Instrumental Pop",
            "Instrumental Rock", "Ethnic", "Gothic", "Darkwave", "Techno-Industrial", "Electronic",
            "Pop-Folk", "Eurodance", "Dream", "Southern Rock", "Comedy", "Cult", "Gangsta",
            "Top 40", "Christian Rap", "Pop/Funk", "Jungle", "Native American", "Cabaret", "New Wave",
            "Psychedelic", "Rave", "Showtunes", "Trailer", "Lo-Fi", "Tribal", "Acid Punk", "Acid Jazz",
            "Polka", "Retro", "Musical", "Rock & Roll", "Hard Rock"
        };

        private static readonly System.Text.Encoding Latin1Encoding = System.Text.Encoding.GetEncoding("iso-8859-1");

        public string? Title { get; set; }
        public string? Artist { get; set; }
        public string? Album { get; set; }
        public string? Year { get; set; }
        public string? Comment { get; set; }
        public int? TrackNumber { get; set; }
        public string? Genre { get; set; }

        public ID3Version Version => TrackNumber.HasValue ? ID3Version.ID3v11 : ID3Version.ID3v1;

        /// <summary>
        /// Attempts to read an ID3v1 tag from the end of the file
        /// </summary>
        public static ID3v1Tag? Read(BinaryReader reader)
        {
            try
            {
                var stream = reader.BaseStream;
                if (stream.Length < 128)
                    return null;

                stream.Seek(-128, SeekOrigin.End);
                var header = reader.ReadBytes(3);

                if (header[0] != 'T' || header[1] != 'A' || header[2] != 'G')
                    return null;

                var tag = new ID3v1Tag
                {
                    Title = ReadString(reader.ReadBytes(30)),
                    Artist = ReadString(reader.ReadBytes(30)),
                    Album = ReadString(reader.ReadBytes(30)),
                    Year = ReadString(reader.ReadBytes(4)),
                    Comment = ReadString(reader.ReadBytes(28))
                };

                var zeroByte = reader.ReadByte();
                var trackByte = reader.ReadByte();

                // ID3v1.1 - if byte 125 is zero and byte 126 is non-zero, it's a track number
                if (zeroByte == 0 && trackByte != 0)
                    tag.TrackNumber = trackByte;
                else if (zeroByte != 0)
                    // Part of comment in ID3v1
                    tag.Comment = tag.Comment != null ? tag.Comment + (char)zeroByte : ((char)zeroByte).ToString();

                var genreIndex = reader.ReadByte();
                if (genreIndex < GenreList.Length)
                    tag.Genre = GenreList[genreIndex];

                return tag;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Writes an ID3v1 tag to the end of the file
        /// </summary>
        public void Write(BinaryWriter writer)
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("TAG"));
            WriteFixedString(writer, Title, 30);
            WriteFixedString(writer, Artist, 30);
            WriteFixedString(writer, Album, 30);
            WriteFixedString(writer, Year, 4);

            if (TrackNumber.HasValue)
            {
                // ID3v1.1 format
                WriteFixedString(writer, Comment, 28);
                writer.Write((byte)0);
                writer.Write((byte)TrackNumber.Value);
            }
            else
            {
                // ID3v1 format
                WriteFixedString(writer, Comment, 30);
            }

            // Genre
            var genreIndex = Genre != null ? Array.IndexOf(GenreList, Genre) : -1;
            writer.Write((byte)(genreIndex >= 0 ? genreIndex : 255));
        }

        private static string? ReadString(byte[] data)
        {
            var length = Array.IndexOf(data, (byte)0);
            if (length < 0) length = data.Length;
            if (length == 0) return null;
            return Latin1Encoding.GetString(data, 0, length).TrimEnd();
        }

        private static void WriteFixedString(BinaryWriter writer, string? value, int length)
        {
            var bytes = new byte[length];
            if (!string.IsNullOrEmpty(value))
            {
                var encoded = Latin1Encoding.GetBytes(value);
                Array.Copy(encoded, bytes, Math.Min(encoded.Length, length));
            }
            writer.Write(bytes);
        }
    }
}