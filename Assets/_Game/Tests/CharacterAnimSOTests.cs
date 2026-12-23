using System.Collections.Generic;
using Game.Data;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    // SPEC-pixel-pivot-phase4 §7 CharacterAnimSOTests (tests 26-27). Data-layer validation,
    // mirrors the existing DataValidationTests style, but scans the real shipped assets under
    // Assets/_Game/Data/Art/ ("every shipped CharacterAnimSO" is a statement about authored
    // content, not just the SO's mechanism).
    public class CharacterAnimSOTests
    {
        private static IEnumerable<CharacterAnimSO> LoadShippedAnims()
        {
            string[] guids = AssetDatabase.FindAssets("t:CharacterAnimSO", new[] { "Assets/_Game/Data/Art" });
            foreach (string guid in guids)
            {
                yield return AssetDatabase.LoadAssetAtPath<CharacterAnimSO>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        [Test]
        public void EveryShippedCharacterAnimSO_HasConsistentFramesAndDurations()
        {
            var anims = new List<CharacterAnimSO>(LoadShippedAnims());
            Assert.IsNotEmpty(anims, "Expected at least one shipped CharacterAnimSO under Assets/_Game/Data/Art/.");

            foreach (CharacterAnimSO anim in anims)
            {
                Assert.AreEqual(anim.Frames.Count, anim.FrameDurationsMs.Count,
                    anim.name + ": frame count must match duration count.");

                for (int i = 0; i < anim.Frames.Count; i++)
                {
                    Assert.IsNotNull(anim.Frames[i], anim.name + ": frame " + i + " is null.");
                }

                foreach (int durationMs in anim.FrameDurationsMs)
                {
                    Assert.Greater(durationMs, 0, anim.name + ": every duration must be > 0.");
                }

                Assert.GreaterOrEqual(anim.FxTriggerFrame, -1, anim.name + ": FxTriggerFrame must be >= -1.");
                Assert.Less(anim.FxTriggerFrame, anim.Frames.Count, anim.name + ": FxTriggerFrame must be < frame count.");
            }
        }

        [Test]
        public void RoomArtLibrarySO_HasNoNullReferencesAndThreeFxFramesEach()
        {
            var lib = AssetDatabase.LoadAssetAtPath<RoomArtLibrarySO>("Assets/_Game/Data/Art/RoomArtLibrary.asset");
            Assert.IsNotNull(lib, "RoomArtLibrary.asset must exist under Assets/_Game/Data/Art/.");

            Assert.IsNotNull(lib.RoomBg);
            Assert.IsNotNull(lib.PropBed);
            Assert.IsNotNull(lib.PropBlanketEdge);
            Assert.IsNotNull(lib.PropDesk);
            Assert.IsNotNull(lib.PropChair);
            Assert.IsNotNull(lib.PropRingLight);
            Assert.IsNotNull(lib.PropShelfDecor);
            Assert.IsNotNull(lib.PropPlant);
            Assert.IsNotNull(lib.CharSitting);
            Assert.IsNotNull(lib.Idle);
            Assert.IsNotNull(lib.Walk);
            Assert.IsNotNull(lib.Selfie);
            Assert.IsNotNull(lib.Thinking);
            Assert.IsNotNull(lib.Sleeping);

            Assert.AreEqual(3, lib.SparkleFrames.Count);
            Assert.AreEqual(3, lib.ThoughtDots.Count);
            Assert.AreEqual(3, lib.ZzzFrames.Count);
        }
    }
}
