using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Unity.VisualScripting;
using Phase = GameSession.Phase;

namespace Dungeon.Tests
{
    // Открыть Window > General > Test Runner > EditMode. Тесты не записывают сцену.
    public class DungeonTests
    {
        [TestCase(0, 0, 0, 0)]
        [TestCase(6, 0, 0, 6)]
        [TestCase(6, 3, 0, 9)]
        [TestCase(6, 4, 2, 12)]
        [TestCase(0, 1, 2, 3)]
        public void TotalCountAddsAllEnemyTypes(int skeletons, int hunters, int golems, int expected)
        {
            var wave = new WaveConfig
            {
                skeletonCount = skeletons,
                hunterCount = hunters,
                golemCount = golems
            };
            Assert.AreEqual(expected, wave.TotalCount);
        }

        [TestCase("skeleton", 30)]
        [TestCase("hunter", 60)]
        [TestCase("golem", 150)]
        public void EnemyHasOneStaticSpriteAndCombatComponents(string enemy, int health)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{enemy}.prefab");
            Assert.IsNotNull(prefab);
            Assert.AreEqual(1, prefab.GetComponentsInChildren<SpriteRenderer>(true).Length);
            var view = prefab.GetComponent<SpriteRenderer>();
            Assert.IsTrue(view.enabled);
            Assert.AreEqual($"Assets/Spirites/{enemy}.png", AssetDatabase.GetAssetPath(view.sprite.texture));
            Assert.IsEmpty(prefab.GetComponentsInChildren<Animator>(true));
            Assert.IsEmpty(prefab.GetComponentsInChildren<ParticleSystem>(true));
            Assert.IsNotNull(prefab.GetComponent<Rigidbody2D>());
            Assert.IsNotNull(prefab.GetComponent<Collider2D>());
            Assert.IsNotNull(prefab.GetComponent<ScriptMachine>().graph);
            var stats = new SerializedObject(prefab.GetComponent<EnemyHealth>());
            Assert.AreEqual(health, stats.FindProperty("maxHealth").floatValue);
        }

        [TestCase(-3, 30, true)]
        [TestCase(0, 30, true)]
        [TestCase(3, 27, true)]
        [TestCase(30, 0, false)]
        [TestCase(150, 0, false)]
        public void DamageKeepsEnemyHealthInRange(int damage, int expected, bool active)
        {
            var testObject = new GameObject("Test enemy");
            try
            {
                var enemy = testObject.AddComponent<EnemyHealth>();
                // В Edit Mode Awake сам не запускается. Задаём здоровье только этому объекту.
                var stats = new SerializedObject(enemy);
                stats.FindProperty("currentHealth").floatValue = 30f;
                stats.ApplyModifiedPropertiesWithoutUndo();
                enemy.TakeDamage(damage);
                Assert.AreEqual(expected, enemy.Health);
                Assert.AreEqual(active, testObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(testObject);
            }
        }
    }

    // Эти проверки входят в Play Mode из EditMode и возвращают редактор обратно.
    public class SessionTests
    {
        private GameSession game;
        private WaveManager waves;
        private Transform canvas;
        private VariableDeclarations player;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            yield return new EnterPlayMode();
            SceneManager.LoadScene("SampleScene", LoadSceneMode.Single);
            for (int i = 0; i < 4; i++) yield return null;
            game = GameObject.Find("WaveManager").GetComponent<GameSession>();
            waves = game.GetComponent<WaveManager>();
            canvas = GameObject.Find("Canvas").transform;
            player = GameObject.Find("keeper").GetComponent<Variables>().declarations;
            Assert.AreEqual(Phase.Intro, game.State);
            Assert.AreEqual(0, Time.timeScale);
            Assert.AreEqual(0, waves.Enemies.Count);
        }

        [UnityTearDown]
        public IEnumerator CloseArena()
        {
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
                yield return new ExitPlayMode();
            }
        }

        private void Click(string path)
        {
            var button = canvas.Find(path).GetComponent<Button>();
            Assert.IsTrue(button.isActiveAndEnabled && button.IsInteractable(), path);
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator PauseResumeDefeatAndRetry()
        {
            Click("Intro/Title screen/Start");
            yield return null;
            Assert.AreEqual(Phase.Battle, game.State);
            Assert.AreEqual(100, game.Health);
            Assert.AreEqual(1, waves.WaveNumber);

            Click("Gameplay/Pause");
            float now = Time.time;
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(Phase.Pause, game.State);
            Assert.AreEqual(now, Time.time);
            Assert.AreEqual("Пауза", canvas.Find("Dialog/Card/Title").GetComponent<Text>().text);
            Click("Dialog/Card/Primary");
            Assert.AreEqual(Phase.Battle, game.State);
            Assert.AreEqual(1, Time.timeScale);

            // Задаём результат удара, чтобы отдельно проверить экран поражения.
            player.Set("Health", 0);
            yield return null;
            yield return null;
            Assert.AreEqual(Phase.Defeat, game.State);
            Assert.AreEqual("Поражение", canvas.Find("Dialog/Card/Title").GetComponent<Text>().text);
            Click("Dialog/Card/Primary");
            yield return null;
            Assert.AreEqual(100, game.Health);
            Assert.AreEqual(1, waves.WaveNumber);
            Assert.AreEqual(Phase.Battle, game.State);
            Assert.IsFalse(canvas.Find("Dialog").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator SkeletonChasesAndStrikes() => CheckAttack("skeleton", 5);

        [UnityTest]
        public IEnumerator HunterChasesAndStrikes() => CheckAttack("hunter", 10);

        [UnityTest]
        public IEnumerator GolemChasesAndStrikes() => CheckAttack("golem", 20);

        private IEnumerator CheckAttack(string name, int damage)
        {
            Click("Intro/Title screen/Start");
            // Оставляем одного врага. Удар выполняет его настоящий граф преследования.
            waves.EndRun();
            var hero = GameObject.Find("keeper").transform;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab");
            var enemy = Object.Instantiate(prefab, hero.position + Vector3.right * 2, Quaternion.identity)
                .GetComponent<EnemyHealth>();
            float full = enemy.Health;
            enemy.TakeDamage(12f);
            double deadline = Time.realtimeSinceStartupAsDouble + 12;
            while (game.Health == 100 && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            yield return null;
            Assert.Less(Vector2.Distance(hero.position, enemy.transform.position), 2f);
            Assert.AreEqual(100 - damage, game.Health);
            Assert.Greater(enemy.Health, full - 12);
            Assert.LessOrEqual(enemy.Health, full);
            var hud = canvas.Find("Gameplay/Keeper status");
            Assert.AreEqual(game.Health, hud.Find("HealthBar").GetComponent<Slider>().value);
            Assert.AreEqual($"{game.Health} / 100", hud.Find("HealthValue").GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator OverheatChangesBothBarAndLabel()
        {
            Click("Intro/Title screen/Start");
            waves.EndRun();
            var gun = GameObject.Find("keeper").GetComponent<FlamethrowerController>();
            // Ускоряем цикл в тесте. Не зависим от положения мыши в редакторе.
            var settings = new SerializedObject(gun);
            settings.FindProperty("heatPerSecond").floatValue = 500f;
            settings.FindProperty("coolingDuration").floatValue = .25f;
            settings.FindProperty("pauseButton").objectReferenceValue = null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            yield return null;
            yield return null;
            gun.BeginFire();
            Assert.IsTrue(gun.Firing);
            var hud = canvas.Find("Gameplay/Keeper status");
            var bar = hud.Find("HeatBar").GetComponent<Slider>();
            var label = hud.Find("HeatLabel").GetComponent<Text>();
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (!gun.Overheated && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.IsFalse(gun.Firing);
            Assert.AreEqual(100f, bar.value);
            Assert.AreEqual("Перегрев", label.text);
            gun.BeginFire();
            Assert.IsFalse(gun.Firing);
            while (gun.Overheated && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.AreEqual(0f, bar.value);
            Assert.AreEqual("Нагрев", label.text);
            Assert.IsFalse(gun.Firing);
            gun.BeginFire();
            Assert.IsTrue(gun.Firing);
        }

        [UnityTest]
        public IEnumerator AllWavesKeepHealthAndEndInVictory()
        {
            // Укороченные интервалы действуют только на время теста в памяти.
            var settings = new SerializedObject(waves);
            settings.FindProperty("firstSpawnDelay").floatValue = .1f;
            settings.FindProperty("spawnInterval").floatValue = .2f;
            settings.FindProperty("waveBreakDuration").floatValue = .25f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            Click("Intro/Title screen/Start");
            player.Set("Health", 68);
            var groups = new int[3];
            var enemies = new int[3, 3];
            int breaks = 0;
            bool between = false;
            double deadline = Time.realtimeSinceStartupAsDouble + 20;
            while (game.State == Phase.Battle && Time.realtimeSinceStartupAsDouble < deadline)
            {
                int wave = waves.WaveNumber - 1;
                if (!between && waves.BreakTimer > 0) breaks++;
                between = waves.BreakTimer > 0;
                int count = 0;
                foreach (var enemy in waves.Enemies)
                {
                    if (!enemy || !enemy.gameObject.activeSelf) continue;
                    count++;
                    int type = enemy.name.StartsWith("skeleton") ? 0 :
                               enemy.name.StartsWith("hunter") ? 1 :
                               enemy.name.StartsWith("golem") ? 2 : -1;
                    Assert.GreaterOrEqual(type, 0, enemy.name);
                    enemies[wave, type]++;
                    enemy.TakeDamage(999f);
                }
                if (count > 0)
                {
                    Assert.AreEqual(3, count);
                    groups[wave]++;
                    Assert.IsFalse(between);
                }
                yield return null;
            }
            Assert.AreEqual(Phase.Victory, game.State);
            Assert.AreEqual(2, breaks);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, groups);
            CollectionAssert.AreEqual(new[,] { {6, 0, 0}, {6, 3, 0}, {6, 4, 2} }, enemies);
            Assert.AreEqual(68, game.Health);
            Assert.AreEqual("Победа", canvas.Find("Dialog/Card/Title").GetComponent<Text>().text);
            Click("Dialog/Card/Primary");
            Assert.IsFalse(waves.Completed);
            Assert.AreEqual(1, waves.WaveNumber);
            Assert.AreEqual(100, game.Health);
        }
    }
}
