using System.Text;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text.RegularExpressions;

/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 0.9
    License: MIT
    Loads / Converts / Saves WAD-Files from/to: 
        .WAD-File, 
        Binary representation of a WAD-File as an array of bytes,
        Extracted Lumps + FileInfo in a directory or a WadMakeFileJson,
        JSON with embedded Base64 Lump Data,
    Lumps are represented in a List and can be added, removed or modified in memory.
    Wad.SeekLumps([LUMPNAME], [LABEL]) will return all Lumps in the WAD with the specified [LUMPNAME] within the Label-Lump specified with [LABEL]. [LABEL] accepts "*" as a wildcard.
    File options can be modified to customize the file format (For example if you wanted to increase pointer sizes from Int32 to Int64, lol) - I recommend using WadFileOptions.Default
    For easy comparison of contents, Lumps can be compared to each other as a whole or by their data content. (For example for finding dupes, deduplicating data content or creating deltas of WADs)

-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    
    The MIT License

    Copyright 2025 RbR / DSS^3LN^HUP^RIFT

    Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the “Software”), to deal in the Software without restriction,
    including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished
    to do so, subject to the following conditions:
    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
    THE SOFTWARE IS PROVIDED “AS IS”, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
    IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH
    THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

namespace WadDaFuq
{
    public class Wad
    {
        public class WadMakeFileModel
        {
            public class Lump
            {
                public string Name { get; set; } = "";
                public string FilePath { get; set; } = "";
                public bool IsLabel { get; set; }
            }
            public string WadType { get; set; } = "PWAD";
            public WadFileOptions Options { get; set; } = WadFileOptions.Default;
            public List<Lump> Lumps { get; set; } = [];

        }
        public class WadFileOptions
        {
            public int LumpNameLength { get; set; } = 8;
            public int PointerSize { get; set; } = 4;
            [JsonIgnore]
            public Type PointerType
            {
                get
                {
                    return PointerSize switch
                    {
                        1 => typeof(char),
                        2 => typeof(Int16),
                        4 => typeof(Int32),
                        8 => typeof(Int64),
                        _ => typeof(Int32),
                    };
                }
            }
            public int WadTypePointerOffset { get; set; } = 0;
            public int NumberOfEntriesPointerOffset { get; set; } = 4;
            public int DirectoryPointerOffset { get; set; } = 8;
            public char StringTerminationCharacter { get; set; } = '\0';
            public int LumpHeaderLength { get { return LumpNameLength + PointerSize * 2; } }
            public static readonly WadFileOptions Default = new();
        }
        public class Lump
        {
            [JsonIgnore]
            private byte[] _binaryData = [];
            public string LumpName { get; set; } = "";
            public bool IsLabel { get; set; } = true;
            [JsonIgnore]
            public byte[] DataHashValue
            {
                get
                {
                    if (BinaryData == null)
                    {
                        return [];
                    }
                    return SHA1.HashData(BinaryData);
                }
            }
            public bool IsEqualTo(Lump lump)
            {
                if (
                    (!DataHashValue.SequenceEqual(lump.DataHashValue))
                    || (LumpName != lump.LumpName)
                    || (this.IsLabel != lump.IsLabel)
                )
                {
                    return false;
                }
                return true;

            }
            public bool IsBinaryDataEqualTo(Lump lump)
            {
                return DataHashValue.SequenceEqual(lump.DataHashValue);
            }
            public byte[] BinaryData
            {
                get
                {
                    return _binaryData;
                }
                set
                {
                    _binaryData = value;
                    IsLabel = (value.Length == 0 || value == null);
                }
            }
            public void ToFile(string filePath)
            {
                File.WriteAllBytes(filePath, BinaryData);
            }
            public static Lump FromFilePath(string filePath, string lumpName = "", WadFileOptions? wadFileOptions = null)
            {
                wadFileOptions ??= WadFileOptions.Default;
                Lump lump = new()
                {
                    BinaryData = File.ReadAllBytes(filePath),
                    LumpName = (lumpName.Length > 0)
                        ? (lumpName.PadRight(wadFileOptions.LumpNameLength, wadFileOptions.StringTerminationCharacter)[..wadFileOptions.LumpNameLength])
                        : (Path.GetFileName(filePath).PadRight(wadFileOptions.LumpNameLength, wadFileOptions.StringTerminationCharacter)[..wadFileOptions.LumpNameLength]),
                };
                lump.LumpName = lump.LumpName.Replace(wadFileOptions.StringTerminationCharacter.ToString(), "");
                return lump;
            }
        }
        public dynamic ConvertBinaryPointerToDynamicType(byte[] binaryData, int pointerOffset)
        {
            Type pointerType = FileOptions.PointerType;
            if (pointerType == typeof(char))
            {
                return BitConverter.ToChar(binaryData, pointerOffset);
            }
            if (pointerType == typeof(Int16))
            {
                return BitConverter.ToInt16(binaryData, pointerOffset);
            }
            if (pointerType == typeof(Int32))
            {
                return BitConverter.ToInt32(binaryData, pointerOffset);
            }
            if (pointerType == typeof(Int64))
            {
                return BitConverter.ToInt64(binaryData, (pointerOffset));
            }
            return BitConverter.ToInt32(binaryData, pointerOffset);
        }
        public enum WadTypes { IWAD, PWAD };
        public WadFileOptions FileOptions { get; set; } = WadFileOptions.Default;
        public WadTypes WadType { get; set; }
        [JsonIgnore]
        public string WadTypeString
        {
            get
            {
                return Encoding.ASCII.GetString(WadFileBinary, FileOptions.WadTypePointerOffset, 4);
            }
        }
        public dynamic NumberOfEntries
        {
            get
            {
                return ConvertBinaryPointerToDynamicType(WadFileBinary, FileOptions.NumberOfEntriesPointerOffset);
            }
        }
        public dynamic LocationOfDirectory
        {
            get
            {
                return ConvertBinaryPointerToDynamicType(WadFileBinary, FileOptions.DirectoryPointerOffset);
            }
        }
        public List<Lump> Lumps { get; set; } = [];
        [JsonIgnore]
        public byte[] LumpInfoBinaryData
        {
            get
            {
                using MemoryStream lumpInfoStream = new();
                dynamic lumpstart = Convert.ChangeType(FileOptions.PointerSize * 3, FileOptions.PointerType);
                foreach (Lump lump in Lumps)
                {
                    string paddedLumpName = lump.LumpName.PadRight(FileOptions.LumpNameLength, FileOptions.StringTerminationCharacter);
                    lumpInfoStream.Write(BitConverter.GetBytes(lumpstart), 0, FileOptions.PointerSize);
                    lumpInfoStream.Write(BitConverter.GetBytes(lump.BinaryData.Length), 0, FileOptions.PointerSize);
                    lumpInfoStream.Write(Encoding.ASCII.GetBytes(paddedLumpName), 0, FileOptions.LumpNameLength);
                    lumpstart += lump.BinaryData.Length;
                }
                lumpInfoStream.Flush();
                return lumpInfoStream.ToArray();
            }
        }
        [JsonIgnore]
        public byte[] DirectoryBinaryData
        {
            get
            {
                using MemoryStream directoryStream = new();
                foreach (Lump lump in Lumps)
                {
                    directoryStream.Write(lump.BinaryData, 0, lump.BinaryData.Length);
                }
                directoryStream.Flush();
                return directoryStream.ToArray();
            }
        }
        [JsonIgnore]
        public byte[] WadHeaderBinaryData
        {
            get
            {
                using MemoryStream wadHeaderFileStream = new();
                dynamic locationOfWadInfos = Convert.ChangeType(DirectoryBinaryData.Length + 4 + FileOptions.PointerSize * 2, FileOptions.PointerType);
                dynamic numberOfEntries = Convert.ChangeType(Lumps.Count, FileOptions.PointerType);
                string? wadTypeString = Enum.GetName(
                    typeof(WadTypes),
                    WadType
                );
                wadTypeString ??= "PWAD";
                wadTypeString = wadTypeString.PadRight(
                    4,
                    FileOptions.StringTerminationCharacter
                );
                wadHeaderFileStream.Write(
                    Encoding.ASCII.GetBytes(
                        wadTypeString
                    ), 0, 4
                );
                wadHeaderFileStream.Write(BitConverter.GetBytes(numberOfEntries), 0, FileOptions.PointerSize);
                wadHeaderFileStream.Write(BitConverter.GetBytes(locationOfWadInfos), 0, FileOptions.PointerSize);
                wadHeaderFileStream.Flush();
                return wadHeaderFileStream.ToArray();
            }
        }
        [JsonIgnore]
        public string JsonString
        {
            get
            {
                return System.Text.Json.JsonSerializer.Serialize(
                    this,
                    new JsonSerializerOptions()
                    {
                        WriteIndented = true
                    }
                );
            }
        }
        [JsonIgnore]
        public byte[] WadFileBinary
        {
            get
            {
                using MemoryStream wadFileStream = new();
                wadFileStream.Write(WadHeaderBinaryData, 0, WadHeaderBinaryData.Length);
                wadFileStream.Write(DirectoryBinaryData, 0, DirectoryBinaryData.Length);
                wadFileStream.Write(LumpInfoBinaryData, 0, LumpInfoBinaryData.Length);
                wadFileStream.Flush();
                return wadFileStream.ToArray();
            }
            set
            {
                Wad w = Wad.FromBinaryData(value);
                this.Lumps = w.Lumps;
                this.WadType = w.WadType;
            }
        }
        public static Wad FromBinaryData(byte[] wadFileBinary, WadFileOptions? wadFileOptions = null)
        {
            Wad wad = new()
            {
                FileOptions = wadFileOptions ?? WadFileOptions.Default
            };
            dynamic numLumps = wad.ConvertBinaryPointerToDynamicType(wadFileBinary, wad.FileOptions.NumberOfEntriesPointerOffset);
            dynamic locationOfDirectory = wad.ConvertBinaryPointerToDynamicType(wadFileBinary, wad.FileOptions.DirectoryPointerOffset);
            string wadType = Encoding.ASCII.GetString(wadFileBinary, 0, 4);
            wad.WadType = wadType == "IWAD" ? WadTypes.IWAD : WadTypes.PWAD;
            for (int i = 0; i < numLumps; i++)
            {
                int lumpInfoOffset = (i * wad.FileOptions.LumpHeaderLength + locationOfDirectory);
                dynamic lumpstart = wad.ConvertBinaryPointerToDynamicType(wadFileBinary, lumpInfoOffset);
                dynamic lumplength = wad.ConvertBinaryPointerToDynamicType(wadFileBinary, lumpInfoOffset + wad.FileOptions.PointerSize);
                string lumpname = Encoding.ASCII.GetString(
                    wadFileBinary,
                    lumpInfoOffset + wad.FileOptions.PointerSize * 2,
                    wad.FileOptions.LumpNameLength
                ).Replace(
                    wad.FileOptions.StringTerminationCharacter.ToString(),
                    ""
                );
                byte[] lumpBinaryData = new byte[lumplength];
                Array.Copy(wadFileBinary, lumpstart, lumpBinaryData, 0, lumplength);
                wad.Lumps.Add(new Lump()
                {
                    LumpName = lumpname,
                    BinaryData = lumpBinaryData
                });
            }
            return wad;
        }
        public static Wad FromFile(string path, WadFileOptions? wadFileOptions = null)
        {
            return FromBinaryData(System.IO.File.ReadAllBytes(path), wadFileOptions);
        }
        public List<Lump> SeekLump(string lumpName, string label = "*")
        {
            List<Lump> foundLumps = [];
            string currentLabel = "";
            foreach (Lump l in Lumps)
            {
                if (l.IsLabel)
                {
                    currentLabel = l.LumpName;
                }
                if (currentLabel == label || label == "*")
                {
                    if (l.LumpName == lumpName || lumpName == "*")
                    {
                        foundLumps.Add(l);
                    }
                }
            }
            return foundLumps;
        }
        public List<Lump> SeekLump(Regex lumpNameRegex, Regex? labelRegex = null) {
            labelRegex ??= new Regex(".*");
            List<Lump> foundLumps = [];
            string currentLabel = "";
            foreach (Lump l in Lumps)
            {
                if (l.IsLabel)
                {
                    currentLabel = l.LumpName;
                }
                if (labelRegex.IsMatch(currentLabel))
                {
                    if (lumpNameRegex.IsMatch(l.LumpName))
                    {
                        foundLumps.Add(l);
                    }
                }
            }
            return foundLumps;
        }
        public void AppendWad(Wad wadToAppend) {
            Lumps.AddRange(wadToAppend.Lumps);
        }

        public void ToFile(string filePath)
        {
            File.WriteAllBytes(filePath, WadFileBinary);
        }
        public void DepackToDirectory(string directoryPath)
        {
            int i = 0;
            WadMakeFileModel wadMakeFileModel = new()
            {
                Options = FileOptions,
                WadType = WadType == WadTypes.PWAD ? "PWAD" : "IWAD"
            };
            foreach (Lump l in Lumps)
            {
                string lumpFileName = i.ToString() + "_" + l.LumpName;
                wadMakeFileModel.Lumps.Add(
                    new WadMakeFileModel.Lump()
                    {
                        FilePath = lumpFileName,
                        Name = l.LumpName,
                        IsLabel = l.IsLabel
                    }
                );
                l.ToFile(Path.Combine(directoryPath, lumpFileName));
                i++;
            }
            File.WriteAllText(
                Path.Combine(directoryPath, "WadMakeFile.json"),
                System.Text.Json.JsonSerializer.Serialize(wadMakeFileModel, new JsonSerializerOptions() { WriteIndented = true })
            );
        }
        public static Wad? PackFromWadMakeFile(string wadMakeFileJsonPath)
        {
            WadMakeFileModel? makeFileModel = System.Text.Json.JsonSerializer.Deserialize<WadMakeFileModel>(File.ReadAllText(wadMakeFileJsonPath));
            if (makeFileModel != null)
            {
                Wad wad = new() { FileOptions = makeFileModel.Options };
                foreach (WadMakeFileModel.Lump l in makeFileModel.Lumps)
                {
                    Lump newLump;
                    if (l.FilePath.StartsWith('/') || l.FilePath.Contains(':') || l.FilePath.StartsWith('\\'))
                    {
                        newLump = Lump.FromFilePath(l.FilePath);
                    }
                    else
                    {
                        newLump = Lump.FromFilePath(Path.Combine(Path.GetDirectoryName(wadMakeFileJsonPath) ?? "", l.FilePath));
                    }
                    newLump.LumpName = l.Name;
                    wad.Lumps.Add(newLump);
                    wad.WadType = makeFileModel.WadType == "PWAD" ? WadTypes.PWAD : WadTypes.IWAD;
                }
                return wad;
            }
            return null;
        }
        public void ToJsonFile(string jsonFilePath)
        {
            File.WriteAllText(
                jsonFilePath,
                JsonString
            );
        }
        public static Wad? FromJsonFile(string filePath)
        {
            if (File.Exists(filePath))
            {
                return System.Text.Json.JsonSerializer.Deserialize<Wad>(File.ReadAllText(filePath));
            }
            return null;
        }
    }
}