
# WadDaFuq 
## A kinda hacked C# WAD-File Swiss-Army-Knife-Subsystem  
Author: RbR / DSS^3LN^HUP^RIFT  
Version: 1.0  
License: MIT NO-AI  
Loads / Converts / Saves WAD-Files from/to:   
- .WAD file
- Binary representation of a WAD-File as an array of bytes  
- Extracted Lumps + FileInfo in a directory or a WadMakeFileJson 
- JSON with embedded Base64 Lump Data
- Converts to derived file formats as well (For example with 255 char lump names or 16 bit pointers)

Lumps are represented in a List and can be added, removed or modified in memory.  
Wad.SeekLumps([LUMPNAME], [LABEL]) will return all Lumps in the WAD with the specified [LUMPNAME]
within the Label-Lump specified with [LABEL]. [LABEL] accepts "*" as a wildcard.  
(Wad.SeekLumps(Regex lumpNameRegex, Regex labelNameRegex) does the same with Regexes)

File options can be modified to customize the file format (For example if you wanted to increase pointer sizes from Int32 to Int64, lol) - I recommend using WadFileOptions.Default  

For easy comparison of contents, Lumps can be compared to each other as a whole or by their data content. (For example for finding dupes, deduplicating data content or creating deltas of WADs)    

It also features functionality to make deltas of WADs, merge and join WADs, cleaning empty labels [...]. See Examples for an overview how to work with it.  

No genAI used.  

See "Examples" directory for usage.  
