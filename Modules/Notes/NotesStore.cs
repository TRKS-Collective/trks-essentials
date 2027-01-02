using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Notes;

/// <summary>Keeps the notes in a file on the own computer, one for each world. The newest note comes first.</summary>
public sealed partial class NotesStore
{
    public const int MaxNotes = 200;

    private const int SaveAfterMs = 1500;

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly string file;
    private long saving;

    public NotesStore(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;

        // The server chooses this name, so only what is harmless in a path stays.
        string world = OnlyHarmless().Replace(api.World.SavegameIdentifier ?? "", "");
        file = Path.Combine(api.GetOrCreateDataPath(Path.Combine("ModData", TrksEssentialsModSystem.LangDomain, "notes")), $"{(world == "" ? "world" : world)}.json");
        Notes = Load();
    }

    public List<Note> Notes { get; }

    public bool IsFull => Notes.Count >= MaxNotes;

    /// <summary>Saves a moment later, so not every letter writes a file.</summary>
    public void SaveSoon()
    {
        if (saving == 0) saving = api.Event.RegisterCallback(_ => SaveNow(), SaveAfterMs);
    }

    public void SaveNow()
    {
        if (saving != 0) api.Event.UnregisterCallback(saving);
        saving = 0;
        try
        {
            // First into a second file: if the computer stops in the middle, the old notes are still there.
            string next = file + ".new";
            File.WriteAllText(next, JsonConvert.SerializeObject(Notes.Where(note => !note.IsEmpty && !note.IsSample), Formatting.Indented));
            File.Move(next, file, overwrite: true);
        }
        catch (Exception e)
        {
            logger.Error("The notes cannot be saved in {0}.", file);
            logger.Error(e);
        }
    }

    private List<Note> Load()
    {
        if (!File.Exists(file)) return [];
        try
        {
            return (JsonConvert.DeserializeObject<List<Note?>>(File.ReadAllText(file)) ?? []).OfType<Note>().Select(Repair).ToList();
        }
        catch (Exception e)
        {
            // Somebody may have edited the file. It is kept, because the next change would replace it.
            string kept = $"{file}.{DateTime.Now:yyyyMMdd-HHmmss}.broken";
            logger.Error("The notes in {0} cannot be read. The file is kept as {1}.", file, kept);
            logger.Error(e);
            File.Copy(file, kept, overwrite: true);
            return [];
        }
    }

    private static Note Repair(Note note)
    {
        note.Id ??= Guid.NewGuid().ToString();
        note.Title ??= "";
        note.Text ??= "";
        note.From ??= "";
        return note;
    }

    [GeneratedRegex("[^A-Za-z0-9_-]")]
    private static partial Regex OnlyHarmless();
}
