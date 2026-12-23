using System.Collections.Generic;

namespace Game.Presentation.Util
{
    /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6: the Bills view's "short history
    /// list". No Core/save state exists for bill history (P2b shipped only the current
    /// tier/arrears/consequence, no log) — adding one would reopen the save schema this
    /// dispatch does not own. This is therefore a deliberately SESSION-LOCAL,
    /// Presentation-only ring buffer, fed by BillPaid/BillMissed as they fire for the
    /// lifetime of the running app; it starts empty on every cold boot / continue. Logged
    /// as a deviation in the phase report rather than silently shipped as if persisted.</summary>
    public sealed class BillHistoryLog
    {
        private const int MaxEntries = 6;
        private readonly List<string> _entries = new List<string>();

        public IReadOnlyList<string> Entries => _entries;

        public void Add(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            _entries.Insert(0, line); // newest first
            if (_entries.Count > MaxEntries) _entries.RemoveAt(_entries.Count - 1);
        }
    }
}
