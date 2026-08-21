using System.Text.RegularExpressions;

/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI (See WadDaFuq.cs)

    EXAMPLES
*/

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
        public static void CloneWads(string[] args)
        {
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

            //Let's clone it by using the Clone method
            Wad clonedWad = myWad.Clone();

            //Let's clone it again by creating a new instance with the FromWad static method
            Wad clonedInstanceWad = Wad.FromWad(myWad);

            //Let's make sure everything was properly cloned
            Console.WriteLine("Cloned WAD 1 is not a reference of source WAD: " + (clonedWad != myWad));
            Console.WriteLine("Cloned WAD 2 is not a reference of source WAD: " + (clonedInstanceWad != myWad));
            int i = 0;
            foreach (Wad.Lump l in myWad.Lumps) {
                Console.WriteLine("Cloned WAD 1 Lump" +i+" is equal to source WAD: " + l.IsEqualTo(clonedWad.Lumps[i]));
                Console.WriteLine("Cloned WAD 2 Lump" +i+" is equal to source WAD: " + l.IsEqualTo(clonedInstanceWad.Lumps[i]));
                Console.WriteLine("Cloned WAD 1 Lump" + i + " is not the same instance as source WAD Lump"+i+": " + (l != clonedWad.Lumps[i]));
                Console.WriteLine("Cloned WAD 2 Lump" + i + " is not the same instance as source WAD Lump" + i + ": " + (l != clonedInstanceWad.Lumps[i]));
                i++;
            }

        }

        public static void DeltaWad(string[] args)
        {
            //Let's assume this is our base WAD and we want to create a mod from it by editing a copy
            Wad baseWad = new Wad() {
                Lumps = [
                    new() { LumpName = "st_start", IsLabel = true },
                    new() { LumpName = "st_data", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "st_end", IsLabel = true },
                    new() { LumpName = "Blabla", IsLabel = true },
                    new() { LumpName = "Blibli", IsLabel = true },
                    new() { LumpName = "st_data2", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "Bleble", IsLabel = true },
                    new() { LumpName = "af_start", IsLabel = true },
                    new() { LumpName = "ag_start", IsLabel = true },
                    new() { LumpName = "af_data", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "ag_end", IsLabel = true },
                    new() { LumpName = "af_end", IsLabel = true },
                    new() { LumpName = "bf_start", IsLabel = true },
                    new() { LumpName = "bg_start", IsLabel = true },
                    new() { LumpName = "bg_end", IsLabel = true },
                    new() { LumpName = "bf_end", IsLabel = true },
                    new() { LumpName = "Blublu", IsLabel = true },
                ]
            };

            //Let's assume this is what we created. af_data has been modified and a few other lumps have been removed
            Wad moddedWad = new Wad()
            {
                Lumps = [
                    new() { LumpName = "st_start", IsLabel = true },
                    new() { LumpName = "st_data", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "st_end", IsLabel = true },
                    new() { LumpName = "Blabla", IsLabel = true },
                    new() { LumpName = "Blibli", IsLabel = true },
                    new() { LumpName = "st_data2", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "Bleble", IsLabel = true },
                    new() { LumpName = "af_start", IsLabel = true },
                    new() { LumpName = "ag_start", IsLabel = true },
                    new() { LumpName = "af_data", IsLabel = false, BinaryData = [0xF, 0xE, 0xE, 0xB] },
                    new() { LumpName = "af_data2", IsLabel = false, BinaryData = [0xF, 0xE, 0xE, 0xB] },
                    new() { LumpName = "ag_end", IsLabel = true },
                    new() { LumpName = "af_end", IsLabel = true }
                ]
            };

            //We can now create a delta of those WADs which will only contain the modified lumps or lumps that are not in the base wad to use as a pwad
            //The 2 boolean parameters define if empty labels should be removed. First one for flat/non-nested labels, second one for nested
            Wad deltaWad = moddedWad.CreateDeltaFromBase(baseWad, false, false);

            //Let's see what's in the delta
            for (int i= 0; i < deltaWad.Lumps.Count; i++) {
                Console.WriteLine((deltaWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + deltaWad.Lumps[i].LumpName + " @Index: " + deltaWad.Lumps.IndexOf(deltaWad.Lumps[i]));
            }

            //We can merge this delta WAD back into the base WAD to get the modded WAD back.
            //This will insert all the lumps of deltaWad into a clone of the baseWad at the correct label locations. Non-existent labels will be created
            Wad recreatedModdedWad = deltaWad.PatchDeltaIntoBase(baseWad);

            //Let's see what's in the recreated wad
            for (int i = 0; i < recreatedModdedWad.Lumps.Count; i++)
            {
                Console.WriteLine((recreatedModdedWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + recreatedModdedWad.Lumps[i].LumpName + " @Index: " + recreatedModdedWad.Lumps.IndexOf(recreatedModdedWad.Lumps[i]));
            }

            List<Wad.Lump> testLumps = recreatedModdedWad.GetLumpsOfLabelPath("af_start->ag_start");
            for (int i = 0; i < testLumps.Count; i++)
            {
                Console.WriteLine((testLumps[i].IsLabel ? "Label: " : "Lump: ") + testLumps[i].LumpName + " @Index: " + recreatedModdedWad.Lumps.IndexOf(testLumps[i]));
            }
        }

        public static void WorkingWithLabels(string[] args) { 
            //Let's create a wad with some labels, nested labels and some data lumps
            Wad myWad = new Wad() {
                Lumps = [
                    new() { LumpName = "st_start", IsLabel = true },
                    new() { LumpName = "st_data", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "st_end", IsLabel = true },
                    new() { LumpName = "Blabla", IsLabel = true },
                    new() { LumpName = "Blibli", IsLabel = true },
                    new() { LumpName = "st_data2", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] },
                    new() { LumpName = "Bleble", IsLabel = true },
                    new() { LumpName = "af_start", IsLabel = true },
                    new() { LumpName = "ag_start", IsLabel = true },
                    new() { LumpName = "af_data", IsLabel = false, BinaryData = [0xF, 0xE, 0xE, 0xB] },
                    new() { LumpName = "af_data2", IsLabel = false, BinaryData = [0xF, 0xE, 0xE, 0xB] },
                    new() { LumpName = "ag_end", IsLabel = true },
                    new() { LumpName = "af_end", IsLabel = true }
                ]
            };

            //Get the label "Blibli" from the wad
            Wad.Lump myLabelLump = myWad.LabelLumps.Where(l => l.LumpName == "Blibli").ToList()[0];

            //Get the last lump of a section ((data)lumps following the given label until the next label)
            Wad.Lump? l = myWad.GetLastLumpOfSection(myLabelLump);

            //Should be "st_data2" as that is the last (data)lump of that section.
            Console.WriteLine(l == null ? "null" : l.LumpName);

            //Let's create a new lump and append it to that section.
            //"Flat label" means that the structure of the wad is treated as flat. It can not be a nested label. The lump is inserted after the given label, right before the next following label.
            //It will not insert anything, if the given label has a nested structure - Nested labels have start end end markers.
            Wad.Lump l2 = new Wad.Lump() { LumpName = "st_newdat", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] };
            myWad.AppendLumpToFlatLabelSection(l2, "Blibli");

            //Get the last lump of a section ((data)lumps following the given label until the next label)
            Wad.Lump? l3 = myWad.GetLastLumpOfSection(myLabelLump);

            //Should be "st_newdat" now.
            Console.WriteLine(l3 == null ? "null" : l3.LumpName);

            //Let's insert a lump before the lump we just inserted and print all the lunps
            if (l3 != null)
            {
                myWad.InsertLumpBeforeLump(new Wad.Lump() { LumpName = "st_insbef", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }, l3);
            }
            for (int i = 0; i < myWad.Lumps.Count; i++)
            {
                Console.WriteLine((myWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myWad.Lumps[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myWad.Lumps[i]));
            }

            Console.WriteLine();

            //Let's insert a lump after the lump we just inserted and print all the lunps
            if (l3 != null)
            {
                myWad.InsertLumpAfterLump(new Wad.Lump() { LumpName = "st_insaft", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }, l3);
            }
            for (int i = 0; i < myWad.Lumps.Count; i++)
            {
                Console.WriteLine((myWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myWad.Lumps[i].LumpName + " @Index: " + myWad.Lumps.IndexOf(myWad.Lumps[i]));
            }

            Console.WriteLine();

            //Let's get the lumps of a specific label path. A label path is a series of (nested) labels following each other
            //(Get all lumps inside the label ag_start inside the label af_start
            List<Wad.Lump> lumpList = myWad.GetLumpsOfLabelPath("af_start->ag_start");
            for (int i = 0; i < lumpList.Count; i++)
            {
                Console.WriteLine((lumpList[i].IsLabel ? "Label: " : "Lump: ") + lumpList[i].LumpName + " @Index: " + lumpList.IndexOf(lumpList[i]));
            }

            Console.WriteLine();

            //Let's append a new lump to that label path and print them again
            myWad.AppendLumpToLabelPath(new Wad.Lump() { LumpName = "lab_ins", IsLabel = false, BinaryData = [0xD, 0xE, 0xA, 0xD, 0xB, 0xE, 0xE, 0xF] }, "af_start->ag_start");
            lumpList = myWad.GetLumpsOfLabelPath("af_start->ag_start");
            for (int i = 0; i < lumpList.Count; i++)
            {
                Console.WriteLine((lumpList[i].IsLabel ? "Label: " : "Lump: ") + lumpList[i].LumpName + " @Index: " + lumpList.IndexOf(lumpList[i]));
            }

            Console.WriteLine();

            //Let's make a copy of that wad and remove all empty labels (Labels that do not contain any (data)lumps.
            Wad myNewWad = myWad.Clone();
            myNewWad.RemoveEmptyLabels();
            for (int i = 0; i < myNewWad.Lumps.Count; i++)
            {
                Console.WriteLine((myNewWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myNewWad.Lumps[i].LumpName + " @Index: " + myNewWad.Lumps.IndexOf(myNewWad.Lumps[i]));
            }

            //Let's make a fresh copy and remove only flat labels (Labels that do not have any start or end indicator and are not nested)
            myNewWad = myWad.Clone();
            for (int i = 0; i < myNewWad.Lumps.Count; i++)
            {
                Console.WriteLine((myNewWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myNewWad.Lumps[i].LumpName + " @Index: " + myNewWad.Lumps.IndexOf(myNewWad.Lumps[i]));
            }
            Console.WriteLine();
            //This should remove Blabla and Bleble named labels since they're empty flat labels
            myNewWad.RemoveEmptyFlatLabels();
            for (int i = 0; i < myNewWad.Lumps.Count; i++)
            {
                Console.WriteLine((myNewWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myNewWad.Lumps[i].LumpName + " @Index: " + myNewWad.Lumps.IndexOf(myNewWad.Lumps[i]));
            }

            Console.WriteLine();

            //Let's make a fresh copy and remove only nested labels
            myNewWad = myWad.Clone();

            //Let's clear the st_start/st_end section of lumps to have an example.
            var lu = myNewWad.SeekLump("st_data")[0];
            myNewWad.Lumps.Remove(lu);
            
            for (int i = 0; i < myNewWad.Lumps.Count; i++)
            {
                Console.WriteLine((myNewWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myNewWad.Lumps[i].LumpName + " @Index: " + myNewWad.Lumps.IndexOf(myNewWad.Lumps[i]));
            }

            Console.WriteLine();
            
            //This should remove st_start and st_end as the section between them is empty
            myNewWad.RemoveEmptyNestedLabels();
            for (int i = 0; i < myNewWad.Lumps.Count; i++)
            {
                Console.WriteLine((myNewWad.Lumps[i].IsLabel ? "Label: " : "Lump: ") + myNewWad.Lumps[i].LumpName + " @Index: " + myNewWad.Lumps.IndexOf(myNewWad.Lumps[i]));
            }
        }
    }
}
