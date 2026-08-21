using WadDaFuq.Examples;

/*
    WadDaFuq - A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem
    Author: RbR / DSS^3LN^HUP^RIFT
    Version: 1.0
    License: MIT NO-AI (See WadDaFuq.cs)

    EXAMPLES
*/

namespace WadDaFuq;

internal class Program
{
    static void Main(string[] args)
    {
        Creating.WadCreationExample(args);
        Creating.WadCreationExampleSimple(args);

        Writing.WriteToFile(args);
        Writing.WriteToJson(args);
        Writing.DepackToDirectory(args);
        Writing.WriteLumpToFile(args);

        Loading.LoadFromFile(args);
        Loading.LoadFromJson(args);
        Loading.LoadFromWadMakeFile(args);
        Loading.LoadLumpFromFile(args);

        WorkingWithWads.ChangingLumpNameLengthAndPointerSize(args);
        WorkingWithWads.JoinWads(args);
        WorkingWithWads.SeekLump(args);
        WorkingWithWads.SeekLumpByRegex(args);
        WorkingWithWads.CompareLumps(args);
        WorkingWithWads.AccessLumpData(args);
        WorkingWithWads.CloneWads(args);
        WorkingWithWads.DeltaWad(args);
        WorkingWithWads.WorkingWithLabels(args);
    }
}
