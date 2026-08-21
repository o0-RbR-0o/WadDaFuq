/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI (See WadDaFuq.cs)

    EXAMPLES
*/

namespace WadDaFuq.Examples
{
    internal class Writing
    {
        public static void WriteToFile(string[] args)
        {
            //Create a WAD, add a label lump and save it to a WAD file
            Wad? myWad = new() { FileOptions = Wad.WadFileOptions.Default };
            myWad.Lumps.Add(
                new Wad.Lump() { IsLabel = true, LumpName = "MYLABEL1" }
            );
            myWad.ToFile("myWad.wad");
        }
        public static void WriteToJson(string[] args)
        {
            //Create a WAD, add a label lump and save it to a json file
            Wad? myWad = new() { FileOptions = Wad.WadFileOptions.Default };
            myWad.Lumps.Add(
                new Wad.Lump() { IsLabel = true, LumpName = "MYLABEL1" }
            );
            myWad.ToJsonFile("myWad.json");
        }
        public static void DepackToDirectory(string[] args)
        {
            //Create a WAD, add a label and a data lump and unpack it to a directory.
            //This will save all lump binary data into seperate files, prefixed with their index number in the file name.
            //It will then save a WadMakeFile.json which contains the WAD configuration and is referencing those lump files.
            Wad? myWad = new() { FileOptions = Wad.WadFileOptions.Default };
            myWad.Lumps.AddRange(
                [
                    new Wad.Lump() { IsLabel = true, LumpName = "MYLABEL1" },
                    new Wad.Lump() { IsLabel = false, LumpName = "MYLUMP1", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            );
            myWad.DepackToDirectory("Out/DepackToDirectory/");
        }

        public static void WriteLumpToFile(string[] args)
        {
            //Create a WAD, add a label and a data lump and save the second lump to a file on the file system
            Wad? myWad = new() { FileOptions = Wad.WadFileOptions.Default };
            myWad.Lumps.AddRange(
                [
                    new Wad.Lump() { IsLabel = true, LumpName = "MYLABEL1" },
                    new Wad.Lump() { IsLabel = false, LumpName = "MYLUMP1", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            );
            myWad.Lumps[1].ToFile("Out/Lumps/myLump.bin");
        }
    }
}
