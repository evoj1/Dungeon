using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;

namespace Dungeon.Tests
{
    public class DungeonTests
    {
        private GameObject testObject;

        [UnityTest]
        public IEnumerator FlamethrowerStartsCold()
        {
            testObject = new GameObject("TestKeeper");

            FlamethrowerController flamethrower =
                testObject.AddComponent<FlamethrowerController>();

            yield return null;

            Assert.AreEqual(0, flamethrower.HeatPercent);
        }

        [UnityTest]
        public IEnumerator EndRunDisablesWaveManager()
        {
            testObject = new GameObject("TestWaves");

            WaveManager waves =
                testObject.AddComponent<WaveManager>();

            Assert.IsTrue(waves.enabled);

            waves.EndRun();

            yield return null;

            Assert.IsFalse(waves.enabled);
        }

        [UnityTest]
        public IEnumerator EnemyDiesAfterFatalDamage()
        {
            testObject = new GameObject("TestEnemy");
            EnemyHealth enemy =
                testObject.AddComponent<EnemyHealth>();

            SerializedObject settings = new SerializedObject(enemy);
            settings.FindProperty("currentHealth").floatValue = 30f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(30f, enemy.Health);
            Assert.IsTrue(testObject.activeSelf);

            enemy.TakeDamage(50f);

            yield return null;

            Assert.AreEqual(0f, enemy.Health);
            Assert.IsFalse(testObject.activeSelf);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(testObject);
        }
    }
}