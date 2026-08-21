/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI (See WadDaFuq.cs)

    EXAMPLES
*/

namespace WadDaFuq.Examples
{
    internal class Creating
    {
        public static void WadCreationExample(string[] args)
        {
            Wad myWad = new()
            {
                FileOptions = new Wad.WadFileOptions()
                {
                    PointerSize = 4,                    //Pointer size in bytes. By default, WAD is using 32-bit (4 bytes) pointer sizes (Int32). Possible modifications are: 8 (Int64), 2 (Int16), 1 (char/byte)
                    WadTypePointerOffset = 0,           //Location of the WAD type indicator. By default the first 4 bytes in a WAD file, containing either characters "IWAD" or "PWAD"
                    NumberOfEntriesPointerOffset = 4,   //Location of the number of lumps in the WAD header. By default following the WAD type, containing an Int32
                    DirectoryPointerOffset = 8,         //Location of the pointer in the WAD header indicating the address of the WAD directory in the file
                    StringTerminationCharacter = '\0',  //Character to terminate and pad strings with, for example lump names
                    LumpNameLength = 8,                 //Length of lump names. By default 8 characters
                },
                WadType = Wad.WadTypes.PWAD,            //Let's make this a PWAD. Possible values are IWAD and PWAD
            };

            //Let's add a label lump to the created WAD
            myWad.Lumps.Add(
                new Wad.Lump()
                {
                    IsLabel = true,
                    LumpName = "MYLABEL1"
                }
            );

            //Let's add a data lump
            myWad.Lumps.Add(
                new Wad.Lump()
                {
                    IsLabel = false,
                    LumpName = "MYLUMP1",
                    BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF]
                }
            );

            //Let's save this to a file
            myWad.ToFile("Out/myWad.wad");
        }

        public static void WadCreationExampleSimple(string[] args)
        {
            //Creating a WAD with the default options (those used for example by vanilla DOOM) is much simpler this way
            Wad myWad = new() { FileOptions = Wad.WadFileOptions.Default, WadType = Wad.WadTypes.PWAD };
            myWad.Lumps.AddRange(
                [
                    new() { IsLabel = true, LumpName = "MYLABEL1" },
                    new() { IsLabel = false, LumpName = "MYLUMP1", BinaryData =  [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            );
            myWad.ToFile("Out/myWad.wad");
        }
    }
}
