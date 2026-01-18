namespace ID3Handler
{
    /// <summary>
    /// Represents ID3 tag versions
    /// </summary>
    public enum ID3Version
    {
        None = 0,
        ID3v1 = 1,
        ID3v11 = 2,
        ID3v22 = 3,
        ID3v23 = 4,
        ID3v24 = 5
    }

    /// <summary>
    /// Main class for reading and writing ID3 tags in MP3 files
    /// </summary>
    public class ID3TagsHandler : IDisposable
    {
        private string _filePath;
        private ID3v1Tag? _id3v1Tag;
        private ID3v2Tag? _id3v2Tag;
        private bool _disposed;
        private bool _writeID3v1 = true;
        private bool _writeID3v2 = true;

        public ID3TagsHandler(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("MP3 file not found", filePath);

            _filePath = filePath;
            LoadTags();
        }

        // Common properties (exist in both v1 and v2)
        public string? Title
        {
            get => _id3v2Tag?.Title ?? _id3v1Tag?.Title;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Title = value;
            }
        }

        public string? Artist
        {
            get => _id3v2Tag?.Artist ?? _id3v1Tag?.Artist;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Artist = value;
            }
        }

        public string? Album
        {
            get => _id3v2Tag?.Album ?? _id3v1Tag?.Album;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Album = value;
            }
        }

        public string? Year
        {
            get => _id3v2Tag?.Year ?? _id3v1Tag?.Year;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Year = value;
            }
        }

        public string? Genre
        {
            get => _id3v2Tag?.Genre ?? _id3v1Tag?.Genre;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Genre = value;
            }
        }

        public string? Comment
        {
            get => _id3v2Tag?.Comment ?? _id3v1Tag?.Comment;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Comment = value;
            }
        }

        public int? TrackNumber
        {
            get => _id3v2Tag?.TrackNumber ?? _id3v1Tag?.TrackNumber;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.TrackNumber = value;
            }
        }

        public byte[]? AlbumArt
        {
            get => _id3v2Tag?.AlbumArt;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.AlbumArt = value;
            }
        }

        public string? AlbumArtMimeType
        {
            get => _id3v2Tag?.AlbumArtMimeType;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.AlbumArtMimeType = value;
            }
        }

        // ID3v2-only properties
        public string? AlbumArtist
        {
            get => _id3v2Tag?.AlbumArtist;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.AlbumArtist = value;
            }
        }

        public string? Composer
        {
            get => _id3v2Tag?.Composer;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Composer = value;
            }
        }

        public int? TotalTracks
        {
            get => _id3v2Tag?.TotalTracks;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.TotalTracks = value;
            }
        }

        public int? DiscNumber
        {
            get => _id3v2Tag?.DiscNumber;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.DiscNumber = value;
            }
        }

        public int? TotalDiscs
        {
            get => _id3v2Tag?.TotalDiscs;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.TotalDiscs = value;
            }
        }

        public string? Lyrics
        {
            get => _id3v2Tag?.Lyrics;
            set
            {
                EnsureID3v2Tag();
                _id3v2Tag!.Lyrics = value;
            }
        }

        public ID3Version Version => _id3v2Tag?.Version ?? (_id3v1Tag != null ? _id3v1Tag.Version : ID3Version.None);

        public bool HasID3v1 => _id3v1Tag != null;
        public bool HasID3v2 => _id3v2Tag != null;

        // Control which versions to write
        public void SetWriteOptions(bool writeID3v2, bool writeID3v1)
        {
            _writeID3v2 = writeID3v2;
            _writeID3v1 = writeID3v1;
        }

        // Upgrade to ID3v2 only (removes ID3v1)
        public void UpgradeToID3v2()
        {
            EnsureID3v2Tag();
            _id3v1Tag = null;
            _writeID3v1 = false;
            _writeID3v2 = true;
        }

        // Downgrade to ID3v1 only (loses ID3v2-specific data!)
        public void DowngradeToID3v1()
        {
            if (_id3v2Tag != null)
            {
                // Copy v2 data to v1 (will truncate/lose some data)
                SyncToID3v1();
            }
            _id3v2Tag = null;
            _writeID3v1 = true;
            _writeID3v2 = false;
        }

        // Keep both tags in sync
        public void UseBothVersions()
        {
            EnsureID3v2Tag();
            _writeID3v1 = true;
            _writeID3v2 = true;
        }

        private void LoadTags()
        {
            using var fileStream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new BinaryReader(fileStream);

            _id3v2Tag = ID3v2Tag.Read(reader);
            _id3v1Tag = ID3v1Tag.Read(reader);

            // Auto-detect write preferences based on existing tags
            _writeID3v2 = _id3v2Tag != null;
            _writeID3v1 = _id3v1Tag != null;
        }

        private void EnsureID3v2Tag()
        {
            if (_id3v2Tag == null)
            {
                _id3v2Tag = new ID3v2Tag();
                _writeID3v2 = true;
            }
        }

        private void SyncToID3v1()
        {
            if (_id3v1Tag == null)
                _id3v1Tag = new ID3v1Tag();

            _id3v1Tag.Title = _id3v2Tag?.Title;
            _id3v1Tag.Artist = _id3v2Tag?.Artist;
            _id3v1Tag.Album = _id3v2Tag?.Album;
            _id3v1Tag.Year = _id3v2Tag?.Year;
            _id3v1Tag.Genre = _id3v2Tag?.Genre;
            _id3v1Tag.Comment = _id3v2Tag?.Comment;
            _id3v1Tag.TrackNumber = _id3v2Tag?.TrackNumber;
        }

        public void Save()
        {
            var tempFile = Path.GetTempFileName();

            try
            {
                using (var inputStream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var outputStream = new FileStream(tempFile, FileMode.Create, FileAccess.Write))
                using (var reader = new BinaryReader(inputStream))
                using (var writer = new BinaryWriter(outputStream))
                {
                    // Skip existing ID3v2 tag if present
                    inputStream.Position = 0;
                    var header = reader.ReadBytes(10);
                    if (header.Length >= 3 && header[0] == 'I' && header[1] == 'D' && header[2] == '3')
                    {
                        var size = ((header[6] & 0x7F) << 21) | ((header[7] & 0x7F) << 14) |
                                   ((header[8] & 0x7F) << 7) | (header[9] & 0x7F);
                        inputStream.Position = 10 + size;
                    }
                    else
                    {
                        inputStream.Position = 0;
                    }

                    // Write ID3v2 tag if requested
                    if (_writeID3v2 && _id3v2Tag != null)
                        _id3v2Tag.Write(writer);

                    // Copy audio data (skip ID3v1 at the end if present)
                    var audioStart = inputStream.Position;
                    var audioEnd = inputStream.Length;

                    if (inputStream.Length >= 128)
                    {
                        inputStream.Seek(-128, SeekOrigin.End);
                        var tag = reader.ReadBytes(3);
                        if (tag[0] == 'T' && tag[1] == 'A' && tag[2] == 'G')
                            audioEnd -= 128;
                    }

                    inputStream.Position = audioStart;
                    var buffer = new byte[81920];
                    long remaining = audioEnd - audioStart;

                    while (remaining > 0)
                    {
                        var toRead = (int)Math.Min(buffer.Length, remaining);
                        var bytesRead = inputStream.Read(buffer, 0, toRead);
                        if (bytesRead == 0) break;
                        writer.Write(buffer, 0, bytesRead);
                        remaining -= bytesRead;
                    }

                    // Write ID3v1 tag if requested
                    if (_writeID3v1)
                    {
                        SyncToID3v1();
                        _id3v1Tag?.Write(writer);
                    }
                }

                File.Delete(_filePath);
                File.Move(tempFile, _filePath);
            }
            catch
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
                throw;
            }
        }

        public void RemoveAllTags()
        {
            _id3v1Tag = null;
            _id3v2Tag = null;
        }

        public void SetAlbumArtFromFile(string imageFilePath)
        {
            if (!File.Exists(imageFilePath))
                throw new FileNotFoundException("Image file not found", imageFilePath);

            AlbumArt = File.ReadAllBytes(imageFilePath);

            // Auto-detect MIME type
            var ext = Path.GetExtension(imageFilePath).ToLower();
            AlbumArtMimeType = ext switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
            }
        }
    }
}