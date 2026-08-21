/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI (See WadDaFuq.cs)

    EXAMPLES
*/

namespace WadDaFuq.Examples
{
    internal class Loading
    {
        public static void LoadFromFile(string[] args)
        {
            //Load a WAD from file with standard options
            Wad? myWad = Wad.FromFile("Out/myWad.wad", Wad.WadFileOptions.Default);
        }
        public static void LoadFromJson(string[] args)
        {
            //Load a WAD from a json file with embedded and base64 encoded lump data
            //(To see how to generate these, look at the writing examples.)
            Wad? myWad = Wad.FromJsonFile("Out/myWadJson.json");
        }
        public static void LoadFromWadMakeFile(string[] args)
        {
            //Load a WAD from a WadMakeFile.
            //A WadMakeFile is basically the same as the json file above but without embedded lump binary data.
            //Instead, it will contain paths to files on the file system which it will read the lump data from.
            Wad? myWad = Wad.PackFromWadMakeFile("Out/DepackToDirectory/WadMakeFile.json");
        }

        public static void LoadLumpFromFile(string[] args)
        {
            //Create a WAD and add a lump from the file system, adding it with the name "MYLUMP"
            Wad? myWad = new() { FileOptions = Wad.WadFileOptions.Default };
            myWad.Lumps.Add(
                Wad.Lump.FromFilePath("Out/Lumps/myLump.bin", "MYLUMP")
            );
        }
    }
}
