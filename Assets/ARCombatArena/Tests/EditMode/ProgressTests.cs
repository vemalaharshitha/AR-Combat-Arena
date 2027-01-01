using System;
using System.Linq;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class ProgressTests
    {
        private static PlayerProfile Fresh() { var p = new PlayerProfile(); p.Repair(); return p; }

        [Test] public void Match_EndsAtTheTarget_OrWithTheLeader_OrInSuddenDeath()
        {
            var match = new MatchScore(3, "A", "B", "C");
            match.Add(1, 1); match.Add(0, 1); match.Add(0, 1);
            Assert.AreEqual(-1, match.Winner);
            Assert.AreEqual(1, match.Place(0)); Assert.AreEqual(2, match.Place(1)); Assert.AreEqual(3, match.Place(2));
            match.TimeUp();
            Assert.AreEqual(0, match.Winner, "The leader wins on time");
            match.Add(1, 9);
            Assert.AreEqual(1, match.Points(1), "Nothing counts after the end");

            var tied = new MatchScore(3, "A", "B");
            tied.TimeUp();
            Assert.IsTrue(tied.SuddenDeath);
            Assert.AreEqual(-1, tied.Winner);
            tied.Add(1, 1);
            Assert.AreEqual(1, tied.Winner);
            StringAssert.StartsWith("B", tied.Standings());
        }

        [Test] public void Levels_OnlyGoUp()
        {
            Assert.AreEqual(1, Progression.Level(0));
            for (int level = 2; level < 40; level++)
            {
                Assert.AreEqual(level, Progression.Level(Progression.XpFor(level)));
                Assert.AreEqual(level - 1, Progression.Level(Progression.XpFor(level) - 1));
            }
            Assert.AreEqual(0.5f, Progression.Share(250), 0.01f);
        }

        [Test] public void OldSave_KeepsItsProgress_AndGetsCredits()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"profile\":{\"displayName\":\"Nova\",\"totalXp\":1234,\"bestScore\":99}}");
            data.profile.Repair();
            Assert.AreEqual(1234, data.profile.totalXp);
            Assert.AreEqual(1234, data.profile.credits);
            Assert.AreEqual(WeaponId.PulseRifle, data.profile.primary);
            Assert.AreEqual(WeaponId.Sidearm, data.profile.secondary);
            data.profile.credits = 0;
            data.profile.Repair();
            Assert.AreEqual(0, data.profile.credits, "The gift comes once");
        }

        [Test] public void Shop_NeedsLevelAndCredits_AndNeverChargesTwice()
        {
            var profile = Fresh();
            var breacher = Arsenal.Find(WeaponId.Breacher);
            profile.credits = 100000;
            Assert.IsFalse(profile.Buy(WeaponId.Breacher), "Level too low");
            profile.totalXp = Progression.XpFor(breacher.Level);
            profile.credits = breacher.Price - 1;
            Assert.IsFalse(profile.Buy(WeaponId.Breacher), "Too few credits");
            profile.credits = breacher.Price + 5;
            Assert.IsTrue(profile.Buy(WeaponId.Breacher));
            Assert.AreEqual(5, profile.credits);
            Assert.IsFalse(profile.Buy(WeaponId.Breacher));
            Assert.IsTrue(profile.Equip(WeaponId.Breacher, true));
            Assert.IsFalse(profile.Equip(WeaponId.Longshot, true), "Not owned");
            Assert.IsTrue(profile.Equip(WeaponId.Sidearm, true));
            Assert.AreEqual(WeaponId.Breacher, profile.secondary, "The two weapons change places");
            profile.weapons.Clear();
            profile.Repair();
            Assert.AreNotEqual(WeaponId.Breacher, profile.secondary, "Nothing stays equipped that is not owned");
        }

        [Test] public void Achievements_AreAwardedOnce_WithTheirReward()
        {
            var profile = Fresh();
            Assert.IsEmpty(Achievements.Award(profile));
            profile.wins = 1;
            int before = profile.credits;
            var earned = Achievements.Award(profile);
            Assert.AreEqual("first_win", earned.Single().Id);
            Assert.AreEqual(before + earned[0].Reward, profile.credits);
            Assert.IsEmpty(Achievements.Award(profile));
            CollectionAssert.AllItemsAreUnique(Achievements.All.Select(a => a.Id));
        }

        [Test] public void Arsenal_HasEveryWeaponOnce_WithWorkingNumbers()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(WeaponId)), Arsenal.Weapons.Select(w => w.Id));
            foreach (var weapon in Arsenal.Weapons)
            {
                Assert.Greater(weapon.Settings.damage, 0);
                Assert.Greater(weapon.Settings.magazine, 0);
                Assert.Greater(weapon.Settings.fireInterval, 0);
                Assert.Greater(weapon.Settings.reloadSeconds, 0);
            }
        }

        // What a player reads must never sound like a work in progress.
        [Test] public void NoScreenShowsDeveloperText([Values] SceneId id)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EditorTools.FoundationBuilder.ScenePath(id));
            var banned = new[] { "demo", "professor", "coming later", "coming soon", "test", "debug", "placeholder", "todo", "lorem", "phase 1", "simulated", "prototype", "no session" };
            foreach (var text in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var word in banned) StringAssert.DoesNotContain(word, text.text.ToLowerInvariant(), id + ": " + text.name);
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:SurvivalConfig"))
            {
                var config = UnityEditor.AssetDatabase.LoadAssetAtPath<SurvivalConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                foreach (var word in banned) StringAssert.DoesNotContain(word, (config.displayName + config.description).ToLowerInvariant());
            }
        }
    }
}
