using System;

namespace Game.Presentation.Character
{
    /// <summary>Answers whether "now" falls in the ambient sleeping window.</summary>
    public interface INightWindow
    {
        bool IsNight(DateTime now);
    }
}
