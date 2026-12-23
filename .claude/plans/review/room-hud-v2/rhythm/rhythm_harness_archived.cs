var sb = new System.Text.StringBuilder();
var dc = Game.Core.DayCycleConfig.Default(); // Wake=2 (06:00), NightStart=7 (21:00) — matches shipped asset per DataValidationTests
System.Func<int,string> H = t => string.Format("{0:00}:00(tick {1}, tod {2}, night={3})", Game.Core.GameTime.HourOfDay(t,8), t, Game.Core.GameTime.TickOfDay(t,8), Game.Core.GameTime.IsNight(t,8,dc));

// Shipped balance (BalanceConfig.asset 32/8, EnergyConfig.asset 100/50/7/64/2.0 per Spec B pins)
var eCfg = new Game.Core.EnergyConfig { MaxEnergy = 100, CostPerPost = 50, RegenPerTick = 7, SleepMaxTicks = 64, SleepClockSpeed = 2.0 };

sb.AppendLine("=== TIMELINE A: 'allocating effort at 00:00' (Spec B §8 greedy-move path, real Core APIs) ===");
{
    var clock = new Game.Core.GameClock(32.0, 8);
    clock.RestoreTo(23); // D2 21:00 — evening, energy banked
    var state = new Game.Core.GameState { Energy = 64 };
    var energy = new Game.Core.EnergyService(state, eCfg, clock);
    var pacing = new Game.Core.PacingService(state, clock, dc);

    sb.AppendLine("  Player on Home at " + H(clock.TotalTicks) + " — GAME NIGHT. Energy=" + energy.Current + " >= CostPerPost(" + energy.CostPerPost + ") => CtaMode=CREATE (only gate is energy; UIRootController.OnCreateClicked:679 has NO time-of-day check).");
    clock.IsPaused = true; // OnCreateClicked:686
    sb.AppendLine("  [+] tapped at 21:00 -> Create modal opens, Clock.IsPaused=true. BeginCreation() has no time gate (SimulationFacade.cs:318).");
    clock.Advance(600.0);
    sb.AppendLine("  Player deliberates 10 real minutes on Concept: clock still " + H(clock.TotalTicks) + " (Advance() returns at GameClock.cs:53 while paused).");
    pacing.AdvanceStage(0);
    sb.AppendLine("  COMMIT Concept (+3h)  -> " + H(clock.TotalTicks) + "  energy=" + energy.Current + " (regen rode Ticked)  <-- PRODUCTION ALLOCATION SCREEN IS NOW OPEN AT 00:00");
    clock.Advance(300.0);
    sb.AppendLine("  Player allocates effort sliders for 5 real minutes at midnight: clock pinned at " + H(clock.TotalTicks) + ".");
    pacing.AdvanceStage(1);
    sb.AppendLine("  COMMIT Production (+3h) -> " + H(clock.TotalTicks) + "  energy=" + energy.Current);
    pacing.AdvanceStage(2);
    sb.AppendLine("  COMMIT Polish (+3h)   -> " + H(clock.TotalTicks) + "  energy=" + energy.Current + "  -> publish at 06:00; k=" + pacing.PostsInBurnoutWindow + " (burnout is the only sanction)");
}

sb.AppendLine("");
sb.AppendLine("=== TIMELINE B: mechanical 'asleep at 09:00' — low-energy REST during the day (SleepFlowState.TickAsleep exit conditions replicated verbatim from SleepFlowState.cs:96-109) ===");
{
    var clock = new Game.Core.GameClock(32.0, 8);
    clock.RestoreTo(11); // D1 09:00 (tickOfDay 3)
    var state = new Game.Core.GameState { Energy = 20 };
    var energy = new Game.Core.EnergyService(state, eCfg, clock);

    bool night = Game.Core.GameTime.IsNight(clock.TotalTicks, clock.TicksPerGameDay, dc);
    bool low = !energy.CanPost;
    sb.AppendLine("  At " + H(clock.TotalTicks) + ": energy=" + energy.Current + " (<50). IsBedAvailable (UIRootController.cs:762-768) = night(" + night + ") || low(" + low + ") = " + (night||low) + " -> REST/bed tap accepted AT 09:00.");
    int startTick = clock.TotalTicks;
    sb.AppendLine("  Asleep from " + H(clock.TotalTicks) + " — clock runs at SleepClockSpeed 2.0 (2 real s/tick):");
    for (int guard = 0; guard < 100; guard++)
    {
        bool atWake = Game.Core.GameTime.TickOfDay(clock.TotalTicks, clock.TicksPerGameDay) == dc.WakeTickOfDay;
        bool full = energy.Current >= energy.Max;
        bool capped = (clock.TotalTicks - startTick) >= eCfg.SleepMaxTicks;
        if (atWake || full || capped) { sb.AppendLine("  WAKE at " + H(clock.TotalTicks) + " energy=" + energy.Current + " (atWake=" + atWake + ", full=" + full + ", capped=" + capped + ") after " + (clock.TotalTicks-startTick) + " ticks = " + ((clock.TotalTicks-startTick)*2.0) + "s real"); break; }
        clock.AdvanceTicks(1);
        sb.AppendLine("    ...asleep through " + H(clock.TotalTicks) + "  energy=" + energy.Current);
    }
    sb.AppendLine("  => the character IS asleep at 09:00 (entry moment) and stays asleep through midday/evening/night to 06:00 — Spec B §5 clause 2's intended 'sleep away the rest of the day'.");
}

sb.AppendLine("");
sb.AppendLine("=== TIMELINE B-EDGE: REST tapped exactly at the 06:00 wake tick ===");
{
    var clock = new Game.Core.GameClock(32.0, 8);
    clock.RestoreTo(10); // 06:00 (tickOfDay 2)
    var state = new Game.Core.GameState { Energy = 20 };
    var energy = new Game.Core.EnergyService(state, eCfg, clock);
    bool night = Game.Core.GameTime.IsNight(clock.TotalTicks, clock.TicksPerGameDay, dc);
    bool low = !energy.CanPost;
    bool atWake = Game.Core.GameTime.TickOfDay(clock.TotalTicks, clock.TicksPerGameDay) == dc.WakeTickOfDay;
    sb.AppendLine("  At " + H(clock.TotalTicks) + ": bed available (night=" + night + " || low=" + low + "), but TickAsleep's FIRST check finds atWake=" + atWake + " -> instant wake, 0 ticks slept, 0 energy restored (empty 'Good morning').");
}

sb.AppendLine("");
sb.AppendLine("=== TIMELINE C: ambient 'sleeping at 09:00' — the pose authority is DEVICE local time (UIRootController.cs:146 LocalTimeNightWindow, polled 1 Hz at :1500-1504), NOT the game clock ===");
{
    var ltw = new Game.Presentation.Character.LocalTimeNightWindow(); // 22:00-06:00 device time
    var t2330 = new System.DateTime(2026, 8, 25, 23, 30, 0);
    var t0121 = new System.DateTime(2026, 8, 25, 1, 21, 0);
    var t1400 = new System.DateTime(2026, 8, 25, 14, 0, 0);
    sb.AppendLine("  LocalTimeNightWindow.IsNight: 23:30 device -> " + ltw.IsNight(t2330) + "; 01:21 device -> " + ltw.IsNight(t0121) + "; 14:00 device -> " + ltw.IsNight(t1400));

    var clock = new Game.Core.GameClock(32.0, 8);
    clock.RestoreTo(3); // game clock 09:00
    var asm = new Game.Presentation.Character.AmbientStateMachine(new Game.Presentation.Character.AmbientRandom(1UL), new float[] { 72f, 112f, 152f });
    asm.SetScreen(Game.Presentation.Views.ScreenKind.Home);
    asm.SetNight(ltw.IsNight(t2330)); // what the 1 Hz poll pushes when playing at device night
    sb.AppendLine("  Playing at device 23:30 while game clock reads " + H(clock.TotalTicks) + ": AmbientStateMachine.Current = " + asm.Current + "  <-- CHARACTER SLEEPING AT GAME 09:00, HUD chip shows 'D0 09:00' + sun glyph");

    var asm2 = new Game.Presentation.Character.AmbientStateMachine(new Game.Presentation.Character.AmbientRandom(1UL), new float[] { 72f, 112f, 152f });
    var clockNight = new Game.Core.GameClock(32.0, 8);
    clockNight.RestoreTo(15); // game 21:00 = game night
    asm2.SetScreen(Game.Presentation.Views.ScreenKind.Home);
    asm2.SetNight(ltw.IsNight(t1400)); // device daytime
    sb.AppendLine("  Converse: game clock at " + H(clockNight.TotalTicks) + " (GAME night, moon glyph on chip) but device 14:00: Current = " + asm2.Current + " — character never sleeps at game night during daytime play.");

    var gcw = new Game.Presentation.Character.GameClockNightWindow(clock, dc);
    var gcwNight = new Game.Presentation.Character.GameClockNightWindow(clockNight, dc);
    sb.AppendLine("  GameClockNightWindow (used ONLY for the bed gate, UIRootController.cs:765): tick 3 -> " + gcw.IsNight(System.DateTime.Now) + "; tick 15 -> " + gcwNight.IsNight(System.DateTime.Now) + " — the game-clock authority exists but the ambient pose was never switched to it.");
}

return sb.ToString();
