using System.Text.RegularExpressions;

namespace WadDaFuq.Examples
{
    internal class WorkingWithWads
    {
        public static void ChangingLumpNameLengthAndPointerSize(string[] args)
        {
            //Let's say you want your own derived WAD format. One that has 255 characters lump names
            //And since you want to port Doom to a 16 bit microwave oven, you need 16 bit pointer sizes (=> 2 bytes. PointerSize = 2)
            //Note that we have to specify the DirectoryPointerOffset in that case. 4 bytes wad type + 2 bytes number of lumps = 6 bytes offset
            Wad myWad16Bit = new Wad()
            {
                FileOptions = new Wad.WadFileOptions()
                {
                    PointerSize = 2,
                    DirectoryPointerOffset = 6,
                    LumpNameLength = 255,
                }
            };
            //Let's add data
            myWad16Bit.Lumps.AddRange(
                [
                    new() { IsLabel = true, LumpName = "THIS IS A VERY LONG LABEL" },
                    new() { IsLabel = false, LumpName = "THIS IS MY VERY LONG LUMP NAME", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            );
            //Let's save it to a file
            myWad16Bit.ToFile("Out/MyWadLongNames16Bit.wad");

            //Let's read it to see everything worked as expected.
            //Note that we have to specify the lump name length to load correctly since it's not specified in the file
            Wad myReadWad = Wad.FromFile(
                "Out/MyWadLongNames16Bit.wad",
                new Wad.WadFileOptions() { 
                    PointerSize = 2,
                    DirectoryPointerOffset= 6,
                    LumpNameLength= 255,
                }    
            );
            //Print what we've read
            for(int i=0; i< myReadWad.Lumps.Count; i++) {
                Console.WriteLine((myReadWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myReadWad.Lumps[i].LumpName + " @Index: " + i);
            }

            //But I can't read 16 bit stuff properly. Halp. Can i convert it back to default?! Yes!
            myWad16Bit.FileOptions = Wad.WadFileOptions.Default;
            myWad16Bit.ToFile("Out/MyWadShortNames32Bit.wad");

            //Let's read it to see everything worked as expected.
            //Note that we have 8 characters lump names in the default again so they have been truncated.
            myReadWad = Wad.FromFile(
                "Out/MyWadShortNames32Bit.wad",
                Wad.WadFileOptions.Default
            );
            //Print what we've read
            for (int i = 0; i < myReadWad.Lumps.Count; i++)
            {
                Console.WriteLine((myReadWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myReadWad.Lumps[i].LumpName + " @Index: " + i);
            }
        }

        public static void JoinWads(string[] args)
        {
            //Let's say you worked on several WADs, each containing a single map or episode.
            //Now you want to join them to a single WAD.
            Wad myWad = Wad.FromFile("Out/myWad.wad", Wad.WadFileOptions.Default);
            myWad.AppendWad(
                Wad.FromFile("Out/MyWadShortNames32Bit.wad", Wad.WadFileOptions.Default)
            );
            myWad.ToFile("Out/MyJoinedWad.wad");

            //Let's read the joined WAD file
            Wad myReadWad = Wad.FromFile(
                "Out/MyJoinedWad.wad",
                Wad.WadFileOptions.Default
            );
            //Print what we've read
            for (int i = 0; i < myReadWad.Lumps.Count; i++)
            {
                Console.WriteLine((myReadWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myReadWad.Lumps[i].LumpName + " @Index: " + i);
            }
        }

        public static void SeekLump(string[] args) {
            //Ok, so: You need to access a specific set of lumps in a WAD.
            //Let's create a WAD first
            Wad myWad = new Wad()
            {
                FileOptions = Wad.WadFileOptions.Default,
                Lumps = [
                    new() { IsLabel = true, LumpName = "LABEL_A"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_B"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_C"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_C", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_D", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            };

            //Get all lumps following (and including) LABEL_A up to the next label lump
            List<Wad.Lump> myResult = myWad.SeekLump("*", "LABEL_A");

            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }

            //Get all lumps named "LUMP_A", of any label
            myResult = myWad.SeekLump("LUMP_A", "*");

            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }

            //Get all lumps named "LUMP_D" following LABEL_C
            myResult = myWad.SeekLump("LUMP_D", "LABEL_C");

            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }

        }

        public static void SeekLumpByRegex(string[] args) {
            //You need to find a specific set of lumps in a WAD that is so specific that you need to specify a regex matching the names and labels
            //Hint: You can store your Regexes somewhere and then use them to query sets of lumps. For example for accessing all lumps of a specific map
            //Let's create a WAD first
            Wad myWad = new Wad()
            {
                FileOptions = Wad.WadFileOptions.Default,
                Lumps = [
                    new() { IsLabel = true, LumpName = "LABEL_A"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_B"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_C"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_C", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_D", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LAMP_1", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            };

            //Search for lumps that contain "_B" in their name within any label, including label lumps
            List<Wad.Lump> myResult = myWad.SeekLump(
                new Regex("_B"), 
                new Regex(".*")
            );
            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }
            
            //Search for lumps that contain "LUMP" in their name within any label containing C, including label lumps
            myResult = myWad.SeekLump(
                new Regex("LUMP"),
                new Regex("C")
            );
            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }

            //Search for lumps that contain "L*MP" in their name within any label containing C, including label lumps
            myResult = myWad.SeekLump(
                new Regex("L*MP"),
                new Regex("C")
            );
            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }

            //Search for lumps that contain an L followed by 3 uppercase characters before an underscore within any label
            myResult = myWad.SeekLump(
                new Regex("L[A-Z]{3}_"),
                new Regex(".*")
            );
            //Print what we found
            for (int i = 0; i < myResult.Count; i++)
            {
                Console.WriteLine((myResult[i].IsLabel ? "Label: " : "Lump: ") + myResult[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myResult[i]));
            }
        }

        public static void CompareLumps(string[] args) {
            //Let's say we need to compare lumps in a WAD (or across multiple WADs)
            //Note: Don't use these kind of comparison loops in production as they have a runtime of O(n^2). Use a better search algorithm.
            //This is just for heaving a readable example.

            //Let's create a WAD first
            Wad myWad = new Wad()
            {
                FileOptions = Wad.WadFileOptions.Default,
                Lumps = [
                    new() { IsLabel = true, LumpName = "LABEL_A"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_B"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_C"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_C", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_D", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LAMP_1", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            };

            //Let's (inefficiently) search for dupes within a specific label:
            List<Wad.Lump> myResult = myWad.SeekLump("*", "LABEL_A");
            List<Wad.Lump> foundDupes = new List<Wad.Lump>();
            foreach(Wad.Lump lump in myResult) {
                foreach (Wad.Lump innerLump in myResult) {
                    if (myResult.IndexOf(innerLump) != myResult.IndexOf(lump)) {
                        if (innerLump.IsEqualTo(lump))
                        {
                            if (!foundDupes.Contains(lump)) { 
                                foundDupes.Add(lump);
                            }
                        }
                    }
                }
            }
            //It should find 2 lumps which are completely identical (2 times a lump named "LUMP_B")
            Console.WriteLine(foundDupes.Count);

            //We need to crunch data a bit, so we're searching for lumps that may have different names but identical data content
            myResult = myWad.SeekLump("*", "LABEL_A");
            foundDupes = new List<Wad.Lump>();
            foreach (Wad.Lump lump in myResult)
            {
                foreach (Wad.Lump innerLump in myResult)
                {
                    if (myResult.IndexOf(innerLump) != myResult.IndexOf(lump))
                    {
                        if (innerLump.IsBinaryDataEqualTo(lump))
                        {
                            if (!foundDupes.Contains(lump))
                            {
                                foundDupes.Add(lump);
                            }
                        }
                    }
                }
            }
            //It should find 3 lumps which contain identical data ("LUMP_A" + 2 times a lump named "LUMP_B")
            Console.WriteLine(foundDupes.Count);
        }

        public static void AccessLumpData(string[] args) {
            //Let's create a WAD first
            Wad myWad = new Wad()
            {
                FileOptions = Wad.WadFileOptions.Default,
                Lumps = [
                    new() { IsLabel = true, LumpName = "LABEL_A"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_B"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = true, LumpName = "LABEL_C"},
                    new() { IsLabel = false, LumpName = "LUMP_A", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_B", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_C", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LUMP_D", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { IsLabel = false, LumpName = "LAMP_1", BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }
                ]
            };

            //Let's get LABEL_A, LUMP_A and modify the binary data.
            Wad.Lump myLump = myWad.SeekLump("LUMP_A", "LABEL_A")[0];
            myLump.BinaryData = [0x5, 0x0, 0x0, 0x5];

            //Let's copy that lump over to LABEL_C, LAMP_1
            Wad.Lump lamp1 = myWad.SeekLump("LAMP_1", "LABEL_C")[0];
            lamp1.BinaryData = myLump.BinaryData;

            //Get the binary representation of the WAD we just changed the lumps of:
            byte[] wadBin = myWad.WadFileBinary;
            
            //Let's clone that wad using the binary data:
            Wad myWad2 = Wad.FromBinaryData(wadBin);

            //Print the lumps
            for (int i = 0; i < myWad2.Lumps.Count; i++)
            {
                Console.WriteLine(
                    (myWad2.Lumps[i].IsLabel ? "Label: " : "Lump: ") 
                    + myWad2.Lumps[i].LumpName 
                    + " DataLength: " 
                    + myWad2.Lumps[i].BinaryData.Length 
                    + " @Index: " 
                    + myWad2.Lumps.IndexOf(myWad2.Lumps[i])
                );
            }
        }
    }
}
