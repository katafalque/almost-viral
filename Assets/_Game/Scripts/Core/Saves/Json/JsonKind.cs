namespace Game.Core.Saves.Json
{
    /// <summary>The JSON value kinds our hand-rolled reader/writer supports. See SPEC-save-load.md §3.</summary>
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object,
    }
}
