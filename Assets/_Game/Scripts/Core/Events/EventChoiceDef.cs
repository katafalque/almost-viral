namespace Game.Core
{
    /// <summary>SPEC-events.md §2.2/§7: one authored choice — button label, one-line
    /// flavour result, and the effects it applies.</summary>
    public sealed class EventChoiceDef
    {
        public readonly string Label;
        public readonly string ResultText;
        public readonly EventEffects Effects;

        public EventChoiceDef(string label, string resultText, EventEffects effects)
        {
            Label = label;
            ResultText = resultText;
            Effects = effects;
        }
    }
}
