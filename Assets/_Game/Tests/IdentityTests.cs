using System.Collections.Generic;
using Game.Core;
using Game.Core.Identity;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-content-identity.md §8 (tests 1-18, 23; tests 19-22 live with the save tests
    // they extend: NewGameFactoryTests, SaveMigrationTests, SaveRoundTripTests,
    // SaveValidationTests).
    public class IdentityTests
    {
        private static readonly string[] Blocklist =
        {
            "fuck", "shit", "bitch", "cunt", "whore", "slut", "dick", "pussy", "penis",
            "vagina", "porn", "rapist", "nigg", "fag", "chink", "kike", "tranny",
            "retard", "nazi", "hitler", "pedoph", "molest", "incest", "kkk", "twat", "wank",
        };

        private static readonly string[] Reserved =
        {
            "admin", "moderator", "mod", "support", "staff", "official", "system",
            "null", "undefined", "almostviral",
        };

        private static IdentityConfig Cfg()
        {
            return new IdentityConfig
            {
                RenameCooldownDays = 7,
                Blocklist = new List<string>(Blocklist),
                Reserved = new List<string>(Reserved),
            };
        }

        // ---- UsernameRules (tests 1-12) ----

        [Test]
        public void Length_Boundaries()
        {
            Assert.AreEqual(UsernameRejection.TooShort, UsernameRules.Validate("ab", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("abc", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("abcdefghijklmno", Cfg())); // 15
            Assert.AreEqual(UsernameRejection.TooLong, UsernameRules.Validate("abcdefghijklmnop", Cfg())); // 16
        }

        [Test]
        public void Charset_RejectsEverythingElse()
        {
            Assert.AreEqual(UsernameRejection.IllegalCharacter, UsernameRules.Validate("mia-vlogs", Cfg()));
            Assert.AreEqual(UsernameRejection.IllegalCharacter, UsernameRules.Validate("mia vlogs", Cfg()));
            Assert.AreEqual(UsernameRejection.IllegalCharacter, UsernameRules.Validate("miá", Cfg()));
            Assert.AreEqual(UsernameRejection.IllegalCharacter, UsernameRules.Validate("mia\U0001F600", Cfg()));
        }

        [Test]
        public void Edges_RejectSeparatorFirstOrLast()
        {
            Assert.AreEqual(UsernameRejection.BadEdge, UsernameRules.Validate(".mia", Cfg()));
            Assert.AreEqual(UsernameRejection.BadEdge, UsernameRules.Validate("mia.", Cfg()));
            Assert.AreEqual(UsernameRejection.BadEdge, UsernameRules.Validate("_mia", Cfg()));
            Assert.AreEqual(UsernameRejection.BadEdge, UsernameRules.Validate("mia_", Cfg()));
        }

        [Test]
        public void AdjacentSeparators_Rejected()
        {
            Assert.AreEqual(UsernameRejection.DoubleSeparator, UsernameRules.Validate("mia..v", Cfg()));
            Assert.AreEqual(UsernameRejection.DoubleSeparator, UsernameRules.Validate("mia__v", Cfg()));
            Assert.AreEqual(UsernameRejection.DoubleSeparator, UsernameRules.Validate("mia._v", Cfg()));
            Assert.AreEqual(UsernameRejection.DoubleSeparator, UsernameRules.Validate("mia_.v", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("mia.v_x", Cfg()));
        }

        [Test]
        public void Whitespace_IsTrimmedNotRejected()
        {
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("  mia  ", Cfg()));

            var state = new GameState();
            var clock = new GameClock(32.0, 8);
            var svc = new IdentityService(state, clock, Cfg());
            Assert.AreEqual(UsernameRejection.None, svc.TryRename("  mia  "));
            Assert.AreEqual("mia", svc.Username);
        }

        [Test]
        public void Normalize_ExactValues()
        {
            Assert.AreEqual("shitposter", UsernameRules.Normalize("Sh1t.P0ster"));
            Assert.AreEqual("miavlogs", UsernameRules.Normalize("MiA.VloGs"));
            Assert.AreEqual("admin", UsernameRules.Normalize("4dmin"));
        }

        [Test]
        public void Blocklist_CatchesLeetAndSeparatorEvasion()
        {
            Assert.AreEqual(UsernameRejection.Blocked, UsernameRules.Validate("Sh1tposter", Cfg()));
            Assert.AreEqual(UsernameRejection.Blocked, UsernameRules.Validate("s.h.i.t.l.o.r.d", Cfg()));
            Assert.AreEqual(UsernameRejection.Blocked, UsernameRules.Validate("5hitlord", Cfg()));
        }

        // This test is the regression guard for the exclusion list; never delete it.
        [Test]
        public void Blocklist_FalsePositiveGuards()
        {
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("peacock", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("tycoon.life", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("classic_bass", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("grapevine", Cfg()));
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("analytics", Cfg()));
        }

        [Test]
        public void Blocklist_ScunthorpeIsAcceptedFalsePositive()
        {
            Assert.AreEqual(UsernameRejection.Blocked, UsernameRules.Validate("scunthorpe", Cfg()));
        }

        [Test]
        public void Reserved_ExactOnNormalized()
        {
            Assert.AreEqual(UsernameRejection.Reserved, UsernameRules.Validate("admin", Cfg()));
            Assert.AreEqual(UsernameRejection.Reserved, UsernameRules.Validate("4dmin", Cfg()));
            Assert.AreEqual(UsernameRejection.Reserved, UsernameRules.Validate("Almost.Viral", Cfg()));
        }

        [Test]
        public void Default_IsItselfValid()
        {
            Assert.AreEqual(UsernameRejection.None, UsernameRules.Validate("creator", Cfg()));
            Assert.AreEqual("creator", GameState.DefaultUsername);
        }

        [Test]
        public void Display_PrefixesAt()
        {
            Assert.AreEqual("@MiA.VloGs", UsernameRules.Display("MiA.VloGs"));
        }

        // ---- Cooldown (tests 13-14) ----

        private static IdentityService MakeService(int lastChangeTick, int totalTicks, string username = "creator")
        {
            var state = new GameState { Username = username, LastUsernameChangeTick = lastChangeTick };
            var clock = new GameClock(32.0, 8);
            // RestoreTo, not AdvanceTicks -- AdvanceTicks clamps to GameClock.MaxTicksPerAdvance
            // (64), which would silently truncate the 100+ tick values these boundary tests need.
            clock.RestoreTo(totalTicks);
            return new IdentityService(state, clock, Cfg());
        }

        [Test]
        public void Cooldown_NeverChanged_AllowsImmediately()
        {
            IdentityService svc = MakeService(-1, 12);
            Assert.IsTrue(svc.CanRename);
            Assert.AreEqual(0, svc.TicksUntilRename);
            Assert.AreEqual(0, svc.DaysUntilRename);
        }

        [Test]
        public void Cooldown_ExactBoundaries()
        {
            IdentityService c2 = MakeService(100, 100);
            Assert.IsFalse(c2.CanRename);
            Assert.AreEqual(56, c2.TicksUntilRename);
            Assert.AreEqual(7, c2.DaysUntilRename);

            IdentityService c3 = MakeService(100, 132);
            Assert.IsFalse(c3.CanRename);
            Assert.AreEqual(24, c3.TicksUntilRename);
            Assert.AreEqual(3, c3.DaysUntilRename);

            IdentityService c4 = MakeService(100, 155);
            Assert.IsFalse(c4.CanRename);
            Assert.AreEqual(1, c4.TicksUntilRename);
            Assert.AreEqual(1, c4.DaysUntilRename);

            IdentityService c5 = MakeService(100, 156);
            Assert.IsTrue(c5.CanRename);
            Assert.AreEqual(0, c5.TicksUntilRename);
            Assert.AreEqual(0, c5.DaysUntilRename);
        }

        // ---- TryRename (tests 15-18) ----

        [Test]
        public void TryRename_Success_MutatesAndFiresOnce()
        {
            var state = new GameState { Username = "creator", LastUsernameChangeTick = -1 };
            var clock = new GameClock(32.0, 8);
            clock.RestoreTo(12);
            var svc = new IdentityService(state, clock, Cfg());

            var fired = new List<string>();
            svc.UsernameChanged += fired.Add;

            UsernameRejection result = svc.TryRename("mia");

            Assert.AreEqual(UsernameRejection.None, result);
            Assert.AreEqual("mia", svc.Username);
            Assert.AreEqual(12, state.LastUsernameChangeTick);
            Assert.AreEqual(1, fired.Count);
            Assert.AreEqual("mia", fired[0]);
        }

        [Test]
        public void TryRename_OnCooldown_IsNoOp()
        {
            var state = new GameState { Username = "creator", LastUsernameChangeTick = 100 };
            var clock = new GameClock(32.0, 8);
            clock.RestoreTo(132);
            var svc = new IdentityService(state, clock, Cfg());

            int fireCount = 0;
            svc.UsernameChanged += _ => fireCount++;

            UsernameRejection result = svc.TryRename("mia");

            Assert.AreEqual(UsernameRejection.CooldownActive, result);
            Assert.AreEqual("creator", state.Username);
            Assert.AreEqual(100, state.LastUsernameChangeTick);
            Assert.AreEqual(0, fireCount);
        }

        [Test]
        public void TryRename_Same_IsUnchangedAndFree()
        {
            var state = new GameState { Username = "mia", LastUsernameChangeTick = -1 };
            var clock = new GameClock(32.0, 8);
            var svc = new IdentityService(state, clock, Cfg());

            int fireCount = 0;
            svc.UsernameChanged += _ => fireCount++;

            Assert.AreEqual(UsernameRejection.Unchanged, svc.TryRename("mia"));
            Assert.AreEqual(-1, state.LastUsernameChangeTick);
            Assert.AreEqual(0, fireCount);

            Assert.AreEqual(UsernameRejection.None, svc.TryRename("Mia")); // case-only IS a real rename
        }

        [Test]
        public void TryRename_Blocked_IsNoOp()
        {
            var state = new GameState { Username = "creator", LastUsernameChangeTick = -1 };
            var clock = new GameClock(32.0, 8);
            var svc = new IdentityService(state, clock, Cfg());

            int fireCount = 0;
            svc.UsernameChanged += _ => fireCount++;

            Assert.AreEqual(UsernameRejection.Blocked, svc.TryRename("Sh1tposter"));
            Assert.AreEqual("creator", state.Username);
            Assert.AreEqual(0, fireCount);
        }

        // ---- Copy map (test 23) ----

        [Test]
        public void Copy_MapIsExact()
        {
            Assert.AreEqual("A bit short — 3 characters or more.", UsernameCopy.For(UsernameRejection.TooShort));
            Assert.AreEqual("That's a long one — 15 characters max.", UsernameCopy.For(UsernameRejection.TooLong));
            Assert.AreEqual("Letters, numbers, dot and underscore only.", UsernameCopy.For(UsernameRejection.IllegalCharacter));
            Assert.AreEqual("Start and end with a letter or number.", UsernameCopy.For(UsernameRejection.BadEdge));
            Assert.AreEqual("No double dots or underscores.", UsernameCopy.For(UsernameRejection.DoubleSeparator));
            Assert.AreEqual("Let's try another one.", UsernameCopy.For(UsernameRejection.Blocked));
            Assert.AreEqual("That one's taken by the app. Try another.", UsernameCopy.For(UsernameRejection.Reserved));
            Assert.AreEqual("", UsernameCopy.For(UsernameRejection.None));
            Assert.AreEqual("", UsernameCopy.For(UsernameRejection.Unchanged));
            Assert.AreEqual("You can change your handle again in 3 day(s).", UsernameCopy.For(UsernameRejection.CooldownActive, 3));
        }
    }
}
