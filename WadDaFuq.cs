using System.Text;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text.RegularExpressions;

/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI
    Loads / Converts / Saves WAD-Files from/to: 
        .WAD-File, 
        Binary representation of a WAD-File as an array of bytes,
        Extracted Lumps + FileInfo in a directory or a WadMakeFileJson,
        JSON with embedded Base64 Lump Data,
    Lumps are represented in a List and can be added, removed or modified in memory.
    Wad.SeekLumps([LUMPNAME], [LABEL]) will return all Lumps in the WAD with the specified [LUMPNAME] within the Label-Lump specified with [LABEL]. [LABEL] accepts "*" as a wildcard.
    File options can be modified to customize the file format (For example if you wanted to increase pointer sizes from Int32 to Int64, lol) - I recommend using WadFileOptions.Default
    For easy comparison of contents, Lumps can be compared to each other as a whole or by their data content. (For example for finding dupes, deduplicating data content or creating deltas of WADs).
    It also features functionality to make deltas of WADs, merge and join WADs, cleaning empty labels [...]. See Examples for an overview how to work with it.

    No genAI used.

-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    
    MIT NON-AI License

    Copyright (c) 2026, RbR / DSS^3LN^HUP^RIFT

    Permission is hereby granted, free of charge, to any person obtaining a copy of the software and associated documentation files (the "Software"),
    to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
    and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions.

    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

    In addition, the following restrictions apply:

    1. The Software and any modifications made to it may not be used for the purpose of training or improving machine learning algorithms,
    including but not limited to artificial intelligence, natural language processing, or data mining. This condition applies to any derivatives,
    modifications, or updates based on the Software code. Any usage of the Software in an AI-training dataset is considered a breach of this License.

    2. The Software may not be included in any dataset used for training or improving machine learning algorithms,
    including but not limited to artificial intelligence, natural language processing, or data mining.

    3. Any person or organization found to be in violation of these restrictions will be subject to legal action and may be held liable
    for any damages resulting from such use.

    4. This software repository contains open-source software licenses that can be modified and used to derive other software licenses.
    However, no derivative, modification or update is allowed to remove the licensing conditions that forbid the use of that derivative
    for the purpose of training, or improving machine learning algorithms, including but not limited to artificial intelligence,
    natural language processing, or data mining.

    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
    DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE
    OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

namespace WadDaFuq
{
    public class Wad
    {
        [JsonIgnore]
        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            WriteIndented = true
        };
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
            public static string LabelStartMarkerSuffix { get; set; } = "_START";
            public static string LabelEndMarkerSuffix { get; set; } = "_END";
            public static string IndicatorWadTypePwad { get; set; } = "PWAD";
            public static string IndicatorWadTypeIwad { get; set; } = "IWAD";
            public int WadTypePointerOffset { get; set; } = 0;
            public int NumberOfEntriesPointerOffset { get; set; } = 4;
            public int DirectoryPointerOffset { get; set; } = 8;
            public char StringTerminationCharacter { get; set; } = '\0';
            public int WadTypeStringLength { get; set; } = 4;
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
            [JsonIgnore]
            public bool IsStartMarker { 
                get { return IsLabel && LumpName.ToUpper().EndsWith(WadFileOptions.LabelStartMarkerSuffix); }
            }
            [JsonIgnore]
            public bool IsEndMarker
            {
                get { return IsLabel && LumpName.ToUpper().EndsWith(WadFileOptions.LabelEndMarkerSuffix); }
            }
            [JsonIgnore]
            public string SuffixFreeLabelName {
                get {
                    return (IsStartMarker) 
                        ? (LumpName[..^(WadFileOptions.LabelStartMarkerSuffix).Length])
                        :(
                            (IsEndMarker)
                                ?(LumpName[..^(WadFileOptions.LabelEndMarkerSuffix).Length])
                                : LumpName
                        );    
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

            public Lump Clone()
            {
                byte[] binaryData = new byte[BinaryData.Length];
                BinaryData.CopyTo(binaryData, 0);
                return new Lump() { 
                    BinaryData = binaryData,
                    LumpName = LumpName,
                    IsLabel = IsLabel
                };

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
                        ? (lumpName.PadRight(
                            wadFileOptions.LumpNameLength, 
                            wadFileOptions.StringTerminationCharacter
                        )[..wadFileOptions.LumpNameLength])
                        : (Path.GetFileName(filePath).PadRight(
                            wadFileOptions.LumpNameLength, 
                            wadFileOptions.StringTerminationCharacter
                        )[..wadFileOptions.LumpNameLength])
                };
                lump.LumpName = lump.LumpName.Replace(
                    wadFileOptions.StringTerminationCharacter.ToString(), 
                    ""
                );
                return lump;
            }
        }
        public enum WadTypes { IWAD, PWAD };
        public WadFileOptions FileOptions { get; set; } = WadFileOptions.Default;
        public WadTypes WadType { get; set; }
        [JsonIgnore]
        public string WadTypeString
        {
            get
            {
                return Encoding.ASCII.GetString(WadFileBinary, FileOptions.WadTypePointerOffset, FileOptions.WadTypeStringLength);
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
        public List<Lump> LabelLumps
        {
            get
            {
                return Lumps.Where(lump => { 
                    return lump.IsLabel; 
                }).ToList();
            }
        }

        [JsonIgnore]
        public byte[] LumpInfoBinaryData
        {
            get
            {
                using MemoryStream lumpInfoStream = new();
                dynamic lumpstart = Convert.ChangeType(FileOptions.PointerSize * 3, FileOptions.PointerType);
                foreach (Lump lump in Lumps)
                {
                    string paddedLumpName = lump.LumpName.PadRight(
                        FileOptions.LumpNameLength, 
                        FileOptions.StringTerminationCharacter
                    );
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
                dynamic locationOfWadInfos = Convert.ChangeType(
                    DirectoryBinaryData.Length 
                    + FileOptions.WadTypeStringLength 
                    + FileOptions.PointerSize * 2, 
                    FileOptions.PointerType
                );
                dynamic numberOfEntries = Convert.ChangeType(
                    Lumps.Count, 
                    FileOptions.PointerType
                );
                string? wadTypeString = Enum.GetName(
                    typeof(WadTypes),
                    WadType
                );
                wadTypeString ??= "PWAD";
                wadTypeString = wadTypeString.PadRight(
                    FileOptions.WadTypeStringLength,
                    FileOptions.StringTerminationCharacter
                );
                wadHeaderFileStream.Write(
                    Encoding.ASCII.GetBytes(
                        wadTypeString
                    ), 0, FileOptions.WadTypeStringLength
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
                    this._jsonSerializerOptions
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
        public static Wad FromBinaryData(byte[] wadFileBinary, WadFileOptions? wadFileOptions = null)
        {
            Wad wad = new()
            {
                FileOptions = wadFileOptions ?? WadFileOptions.Default
            };
            dynamic numLumps = wad.ConvertBinaryPointerToDynamicType(
                wadFileBinary, 
                wad.FileOptions.NumberOfEntriesPointerOffset
            );
            dynamic locationOfDirectory = wad.ConvertBinaryPointerToDynamicType(
                wadFileBinary, 
                wad.FileOptions.DirectoryPointerOffset
            );
            string wadType = Encoding.ASCII.GetString(wadFileBinary, 0, wad.FileOptions.WadTypeStringLength);
            wad.WadType = wadType == WadFileOptions.IndicatorWadTypeIwad ? WadTypes.IWAD : WadTypes.PWAD;
            for (int i = 0; i < numLumps; i++)
            {
                int lumpInfoOffset = (i * wad.FileOptions.LumpHeaderLength + locationOfDirectory);
                dynamic lumpstart = wad.ConvertBinaryPointerToDynamicType(
                    wadFileBinary, 
                    lumpInfoOffset
                );
                dynamic lumplength = wad.ConvertBinaryPointerToDynamicType(
                    wadFileBinary, 
                    lumpInfoOffset 
                    + wad.FileOptions.PointerSize
                );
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
        public List<Lump> SeekLump(Regex lumpNameRegex, Regex? labelRegex = null)
        {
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
        public string GetLumpLabel(Lump lump) {
            string currentLabel = "";
            foreach (Lump l in Lumps)
            {
                if (l.IsLabel)
                {
                    currentLabel = l.LumpName;
                }
                else if (lump == l)
                {
                    break;
                }
            }
            return currentLabel;
        }
        public void AppendWad(Wad wadToAppend) {
            
            Lumps.AddRange(wadToAppend.Clone().Lumps);
        }
        public static Wad FromWad(Wad sourceWad) { 
            return sourceWad.Clone();
            
        }
        public Wad Clone() {
            Wad w = new()
            {
                FileOptions = new WadFileOptions()
                {
                    DirectoryPointerOffset = FileOptions.DirectoryPointerOffset,
                    LumpNameLength = FileOptions.LumpNameLength,
                    NumberOfEntriesPointerOffset = FileOptions.NumberOfEntriesPointerOffset,
                    PointerSize = FileOptions.PointerSize,
                    StringTerminationCharacter = FileOptions.StringTerminationCharacter,
                    WadTypePointerOffset = FileOptions.WadTypePointerOffset,
                },
                WadType = this.WadType
            };
            foreach (Lump lump in Lumps) { 
                w.Lumps.Add(lump.Clone());
            }
            return w;            
        }
        public Wad CreateDeltaFromBase(Wad baseWad, bool keepEmptyFlatLabels = false, bool keepEmptyNestedLabels = false) {
            Wad deltaWad = this.Clone();
            foreach (Lump l in Lumps) {
                string label = GetLumpLabel(l); 
                List<Lump> foundLumps = baseWad.SeekLump(l.LumpName, label);
                if (foundLumps != null)
                {
                    foreach (Lump fLump in foundLumps) {
                        if (l.IsEqualTo(fLump)) {
                            List<Lump> removeLumps = deltaWad.SeekLump(l.LumpName, label);
                            foreach (Lump rl in removeLumps) {
                                if (!rl.IsLabel)
                                {
                                    deltaWad.Lumps.Remove(rl);
                                }
                            }
                        }
                    }
                }
            }
            deltaWad.RemoveEmptyLabels(keepEmptyFlatLabels, keepEmptyNestedLabels);
            return deltaWad;
        }
        public Wad PatchDeltaIntoBase(Wad baseWad, bool removeDupes = true) {
            Wad patchedWad = baseWad.Clone();
            List<string> path = [];
            Lump? lastLabel = null;
            foreach (Lump l in Lumps) {
                if (l.IsLabel)
                {
                    if (!l.IsEndMarker)
                    {
                        if (lastLabel != null)
                        {
                            if (!(lastLabel.IsStartMarker || lastLabel.IsEndMarker))
                            {
                                path.Remove(path.Last());
                            }
                        }
                        path.Add(l.LumpName);
                    }
                    else if (l.IsEndMarker)
                    {
                        path.Remove(path.Last());
                    }
                    lastLabel = l;
                }
                else if(!l.IsLabel)
                {
                    string lumpName = l.LumpName;
                    string pathToAppendTo = String.Join("->", path);
                    string seekPath = path.Count > 0 ? path.Last() : "";
                    if (removeDupes)
                    {
                        List<Lump> existingLump = patchedWad.SeekLump(lumpName, seekPath);
                        foreach (Lump dl in existingLump)
                        {
                            patchedWad.Lumps.Remove(dl);
                        }
                    }
                    patchedWad.AppendLumpToLabelPath(l.Clone(), pathToAppendTo);
                }
            }
            return patchedWad;
        }
        public Lump? GetLastLumpOfSection(Lump labelLump) { 
            if (labelLump != null) { 
                int lumpIndex = Lumps.IndexOf(labelLump);
                Lump? lastLump = null;
                for (int i = lumpIndex +1; i < Lumps.Count; i++) {
                    if (!Lumps[i].IsLabel)
                    {
                        lastLump = Lumps[i];
                    }
                    else {
                        break;
                    }
                }
                return lastLump;                
            }
            return null;
        }
        public void AppendLumpToFlatLabelSection(Lump lump, string labelName) {
            Lump? foundLabelLump = null;
            Lump? followingLabelLump = null;
            foreach (Lump l in Lumps) {
                if (l.LumpName == labelName && l.IsLabel && !l.IsStartMarker && !l.IsEndMarker) {
                    foundLabelLump = l;
                }
                if (foundLabelLump != null && l.LumpName != labelName && l.IsLabel && !l.IsStartMarker && !l.IsEndMarker) {
                    followingLabelLump = l;
                    break;
                }
            }
            if (followingLabelLump != null) { 
                Lumps.Insert(Lumps.IndexOf(followingLabelLump), lump);
            }
        }
        public void InsertLumpBeforeLump(Lump lumpToInsert, Lump lumpToFind) { 
            int lumpToFindIndex = Lumps.IndexOf(lumpToFind);
            if (lumpToFindIndex <= 0)
            {
                Lumps.Insert(0, lumpToInsert);
            }
            else 
            { 
                Lumps.Insert(lumpToFindIndex, lumpToInsert);
            }
        }
        public void InsertLumpAfterLump(Lump lumpToInsert, Lump lumpToFind)
        {
            int lumpToFindIndex = Lumps.IndexOf(lumpToFind);
            if (lumpToFindIndex <= 0 || lumpToFindIndex >= Lumps.Count-1)
            {
                Lumps.Add(lumpToInsert);
            }
            else
            {
                Lumps.Insert(lumpToFindIndex+1, lumpToInsert);
            }
        }

        public List<Lump> GetLumpsOfLabelPath(string labelPath)
        {
            List<Lump> lumpsOfLabel = [];
            List<string> splitLabelPath = [.. labelPath.Split("->")];
            int labelIndex = 0;
            Lump? lastLabelLump = null;
            if (splitLabelPath.Count > 0)
            {
                foreach (Lump labelLump in LabelLumps)
                {
                    if (labelLump.LumpName == splitLabelPath[labelIndex])
                    {
                        labelIndex++;
                        lastLabelLump = labelLump;
                    }
                    if (labelIndex == splitLabelPath.Count)
                    {
                        if (lastLabelLump != null)
                        {
                            for (int i = Lumps.IndexOf(lastLabelLump); i < Lumps.Count; i++)
                            {
                                if (i != Lumps.IndexOf(lastLabelLump))
                                {
                                    if (!Lumps[i].IsLabel)
                                    {
                                        lumpsOfLabel.Add(Lumps[i]);
                                    }
                                    else
                                    {
                                        break;
                                    }
                                }
                            }
                            break;
                        }
                    }
                }
            }
            return lumpsOfLabel;
        }

        public void AppendLumpToLabelPath(Lump lump, string labelPath)
        {
            List<string> labels = [.. labelPath.Split("->")];
            labels.RemoveAll(x => x.Length == 0);
            if (labels.Count == 0) {
                if (Lumps.Count != 0)
                {
                    Lump? lastLumpOfSection = GetLastLumpOfSection(Lumps[0]);
                    if ((lastLumpOfSection != null))
                    {
                        InsertLumpAfterLump(lump, lastLumpOfSection);
                        return;
                    }
                }
                Lumps.Add(lump);
                return;
            }
            Lump? insertAfterLump = null;
            int searchForIndex = 0;
            List<Lump> allLabelLumps = LabelLumps;
            bool done = false;
            foreach (Lump currentLabelLump in LabelLumps) {
                if (currentLabelLump.LumpName == labels[searchForIndex]) { 
                    
                    insertAfterLump = currentLabelLump;
                    searchForIndex++;
                    if (searchForIndex >= labels.Count)
                    {
                        done = true;
                        break;
                    }
                }
            }
            if (!done)
            {
                Lump lumpToInsert = new() { IsLabel = true, LumpName = labels[searchForIndex] };
                Lump? endLumpToInsert = lumpToInsert.IsStartMarker ? lumpToInsert.Clone() : null;
                if (endLumpToInsert != null) {
                    endLumpToInsert.LumpName = endLumpToInsert.SuffixFreeLabelName 
                        + (
                            lumpToInsert.LumpName.EndsWith(
                                WadFileOptions.LabelStartMarkerSuffix.Last()
                        ) 
                        ? WadFileOptions.LabelEndMarkerSuffix 
                        : WadFileOptions.LabelStartMarkerSuffix.ToLower()
                    );
                }
                if (insertAfterLump != null)
                {
                    Lump? lastLumpOfSection = GetLastLumpOfSection(insertAfterLump);
                    InsertLumpAfterLump(
                            lumpToInsert,
                            lastLumpOfSection ?? insertAfterLump
                    );
                    if (endLumpToInsert != null)
                    {
                        InsertLumpAfterLump(endLumpToInsert, lumpToInsert);
                    }
                }
                else
                {
                    Lumps.Add(
                        lumpToInsert
                    );
                    if (endLumpToInsert != null) { 
                        Lumps.Add(endLumpToInsert );
                    }
                }
                AppendLumpToLabelPath(lump, labelPath);
            }
            else {
                if (insertAfterLump != null)
                {
                    Lump? lastLumpOfSection = GetLastLumpOfSection(insertAfterLump);
                    InsertLumpAfterLump(
                        lump,
                        lastLumpOfSection ?? insertAfterLump
                    );
                }
            }
        }

        public void RemoveEmptyLabels(bool keepEmptyFlatLabels = false, bool keepEmptyNestedLabels = false) {
            int numLumpsBefore = Lumps.Count;
            List<string> emptyLabels = [];
            Lump? currentLabelLump;
            Lump? lastLabelLump = null;
            bool wasLastLumpLabel = false;
            foreach (Lump l in Lumps)
            {
                if (l.IsLabel)
                {
                    currentLabelLump = l;
                    if (wasLastLumpLabel && lastLabelLump != null)
                    {
                        bool areLastAndCurrentLabelNamesEqual = lastLabelLump.SuffixFreeLabelName == currentLabelLump.SuffixFreeLabelName;
                        if (lastLabelLump.IsStartMarker && currentLabelLump.IsEndMarker && areLastAndCurrentLabelNamesEqual && !keepEmptyNestedLabels)
                        {
                            emptyLabels.Add(lastLabelLump.LumpName);
                            emptyLabels.Add(currentLabelLump.LumpName);
                        }
                        else if (!lastLabelLump.IsStartMarker && !lastLabelLump.IsEndMarker && !keepEmptyFlatLabels)
                        {
                            emptyLabels.Add(lastLabelLump.LumpName);
                        }
                    }
                    lastLabelLump = l;
                }
                wasLastLumpLabel = l.IsLabel;
            }
            if (lastLabelLump != null && !lastLabelLump.IsEndMarker && wasLastLumpLabel && !keepEmptyFlatLabels)
            {
                emptyLabels.Add(lastLabelLump.LumpName);
            }
            foreach (string label in emptyLabels) {
                Lumps.Remove(SeekLump(label, label)[0]);
            }
            if (numLumpsBefore != Lumps.Count) {
                RemoveEmptyLabels(keepEmptyFlatLabels, keepEmptyNestedLabels);
            }
        }
        public void RemoveEmptyFlatLabels()
        {
            RemoveEmptyLabels(false, true);
        }
        public void RemoveEmptyNestedLabels()
        {
            RemoveEmptyLabels(true, false);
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
                WadType = WadType == WadTypes.PWAD ? WadFileOptions.IndicatorWadTypePwad : WadFileOptions.IndicatorWadTypeIwad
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
                System.Text.Json.JsonSerializer.Serialize(wadMakeFileModel, this._jsonSerializerOptions)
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
                    wad.WadType = makeFileModel.WadType == WadFileOptions.IndicatorWadTypePwad ? WadTypes.PWAD : WadTypes.IWAD;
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