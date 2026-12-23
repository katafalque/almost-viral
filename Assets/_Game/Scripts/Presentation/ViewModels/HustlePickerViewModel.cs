using System.Collections.Generic;

namespace Game.Presentation.ViewModels
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: the hustle picker's static
    /// content, rebuilt fresh (the ShopViewModel precedent) every time the picker
    /// opens and after every successful TryWork.</summary>
    public sealed class HustlePickerViewModel
    {
        public IReadOnlyList<HustleRowVM> Rows { get; }
        public int TicksRemainingToday { get; }

        public HustlePickerViewModel(IReadOnlyList<HustleRowVM> rows, int ticksRemainingToday)
        {
            Rows = rows;
            TicksRemainingToday = ticksRemainingToday;
        }
    }
}
