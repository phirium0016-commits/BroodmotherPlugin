using Divine.Entity;
using Divine.Entity.Entities.Units;
using Divine.Entity.Entities.Units.Heroes;
using Divine.Entity.Entities.Abilities;
using Divine.Extensions;
using Divine.Game;
using Divine.Input;
using Divine.Menu;
using Divine.Menu.EventArgs;
using Divine.Menu.Items;
using Divine.Numerics;
using Divine.Particle;
using Divine.Service;
using Divine.Update;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BroodmotherPlugin
{
    internal sealed class Bootstrap : Bootstrapper
    {
        // Constants
        private const float OrderIntervalFollow = 2.8f;
        private const float OrderIntervalChase = 2.4f;
        private const float OrderIntervalFarm = 2.0f;
        private const float OrderIntervalFar = 3.2f;
        private const float OrderIntervalJuggle = 0.45f;
        private const float JuggleReissueDistance = 140f;
        private const float SpiderCacheTtl = 0.12f;
        private const float StackFirstHitMelee = 53f;
        private const float StackPerStackShift = 0.4f;

        // Camp points
        private readonly Vector3[][] campPoints = new Vector3[][]
        {
            new Vector3[] { new Vector3(-742, 4325, 134), new Vector3(-682, 3881, 236) },
            new Vector3[] { new Vector3(2943, -796, 256), new Vector3(2817, -53, 256) },
            new Vector3[] { new Vector3(4082, -5526, 128), new Vector3(4181, -6368, 128) },
            new Vector3[] { new Vector3(8255, -734, 256), new Vector3(8204, -1369, 256) },
            new Vector3[] { new Vector3(-4806, 4534, 128), new Vector3(-4884, 5071, 128) },
            new Vector3[] { new Vector3(4284, -4110, 128), new Vector3(3622, -4505, 128) },
            new Vector3[] { new Vector3(-2121, -3921, 128), new Vector3(-1564, -4531, 128) },
            new Vector3[] { new Vector3(262, -4751, 136), new Vector3(333, -4101, 254) },
            new Vector3[] { new Vector3(-4509, 361, 256), new Vector3(-5031, 1121, 128) },
            new Vector3[] { new Vector3(4072, -421, 256), new Vector3(4276, -1359, 128) },
            new Vector3[] { new Vector3(-1274, -4908, 128), new Vector3(-812, -5282, 128) },
            new Vector3[] { new Vector3(1515, 8209, 128), new Vector3(792, 8152, 128) },
            new Vector3[] { new Vector3(455, 3965, 134), new Vector3(-78, 3932, 136) },
            new Vector3[] { new Vector3(-4144, 322, 256), new Vector3(-5031, 1121, 128) },
            new Vector3[] { new Vector3(316, -8138, 134), new Vector3(954, -8538, 136) },
            new Vector3[] { new Vector3(-2529, -7737, 134), new Vector3(-2690, -7154, 134) },
            new Vector3[] { new Vector3(-479, 7639, 134), new Vector3(-551, 6961, 128) },
            new Vector3[] { new Vector3(-4743, 7534, 0), new Vector3(-4832, 7136, 0) },
            new Vector3[] { new Vector3(1348, 3263, 128), new Vector3(1683, 3710, 128) },
            new Vector3[] { new Vector3(7969, 1047, 256), new Vector3(7681, 695, 256) },
            new Vector3[] { new Vector3(-7735, -183, 256), new Vector3(-7436, 685, 256) },
            new Vector3[] { new Vector3(-3962, 7564, 0), new Vector3(-4521, 7474, 8) },
            new Vector3[] { new Vector3(-2589, 4502, 256), new Vector3(-2651, 5138, 256) },
            new Vector3[] { new Vector3(3522, -8186, 8), new Vector3(4028, -7376, 0) },
            new Vector3[] { new Vector3(1501, -4208, 256), new Vector3(1094, -5103, 136) },
            new Vector3[] { new Vector3(-4338, 4903, 128), new Vector3(-5198, 4877, 128) },
            new Vector3[] { new Vector3(-7757, -1219, 256), new Vector3(-7693, -727, 256) },
            new Vector3[] { new Vector3(4781, -7812, 8), new Vector3(4510, -7260, 82) },
        };

        // Pull points
        private readonly (Vector3 pos, string name)[][] pullLanePoints = new (Vector3, string)[][]
        {
            new (Vector3, string)[] { (new Vector3(2266.9f, 5839.9f, 136f), "Top"), (new Vector3(3503.1f, 2892.1f, 136f), "Mid"), (new Vector3(6344.7f, 1852.7f, 136f), "Bot") },
            new (Vector3, string)[] { (new Vector3(-6599.8f, -2183.7f, 128f), "Top"), (new Vector3(-3945.1f, -3491.4f, 136.8f), "Mid"), (new Vector3(-2440.2f, -6167f, 128f), "Bot") }
        };

        private readonly float[][] pullCreepTravelTime = new float[][]
        {
            new float[] { 25f, 20f, 25f }, // Radiant
            new float[] { 25f, 20f, 25f }  // Dire
        };

        // Menu items
        private MenuSwitcher mainToggle;
        private MenuSwitcher showPanelToggle;
        private MenuHoldKey gatherKey;
        private MenuSlider gatherDelay;
        private MenuHoldKey juggleKey;
        private MenuSelector juggleMode;
        private MenuSlider juggleRadius;
        private MenuSlider juggleCount;
        private MenuSwitcher autoFollowToggle;
        private MenuSlider autoFollowCount;
        private MenuSlider autoFollowRadius;
        private MenuSwitcher autoChaseToggle;
        private MenuSlider autoChaseRadius;
        private MenuSwitcher autoSplitToggle;
        private MenuSlider autoSplitMax;
        private MenuSwitcher autoFarmToggle;
        private MenuSlider autoFarmRadius;
        private MenuSlider autoFarmCampRange;
        private MenuSlider playerOverride;
        private MenuSwitcher autoStackToggle;
        private MenuHoldKey stackKey;
        private MenuSlider stackRadius;
        private MenuSwitcher autoSoulRingToggle;
        private MenuSwitcher smartBloodthornToggle;
        private MenuSlider bloodthornRange;
        private MenuSlider bloodthornHPThreshold;
        private MenuSlider bloodthornDelay;
        private MenuSwitcher webHelperToggle;
        private MenuSwitcher showWebPointsOnlyAlt;
        private MenuSwitcher webClickToCast;
        private MenuSwitcher pullToggle;
        private MenuHoldKey pullKey;
        private MenuSelector pullMode;
        private MenuSlider pullLaneCount;
        private MenuSwitcher pullShowLines;
        private MenuSwitcher pullShowText;

        private Hero broodmother;
        private readonly List<Unit> spiders = new List<Unit>();
        private readonly Dictionary<Unit, float> lastOrderTime = new Dictionary<Unit, float>();
        private readonly Dictionary<Unit, Vector3> jugglePositions = new Dictionary<Unit, Vector3>();
        private readonly Dictionary<Unit, float> followLastOrder = new Dictionary<Unit, float>();
        private readonly Dictionary<Unit, float> chaseLastOrder = new Dictionary<Unit, float>();
        private readonly Dictionary<Unit, float> farmLastOrder = new Dictionary<Unit, float>();
        private readonly Dictionary<Unit, Unit> splitTarget = new Dictionary<Unit, Unit>();
        private readonly Dictionary<Unit, float> playerOverrideUntil = new Dictionary<Unit, float>();

        private float lastSpiderCacheTime;
        private float lastUpdateTime;
        private bool juggling;
        private bool juggleWasDown;
        private bool juggleToggleActive;
        private readonly List<Unit> juggleActiveIds = new List<Unit>();
        private float lastJuggleOrderTime;
        private float lastGatherTime;
        private Vector3 lastGatherPos;

        private static readonly Random random = new Random();

        protected override void OnMainActivate()
        {
            var menu = MenuManager.HeroesMenu.AddMenu("Broodmother Helper");

            // Main
        mainToggle = menu.AddSwitcher("Enable", true);
        showPanelToggle = menu.AddSwitcher("Show Panel", true);

        // Manual control
        gatherKey = menu.AddHoldKey("Gather Spiders", Key.None);
        gatherDelay = menu.AddSlider("Gather Delay (ms)", 30, 300, 50);

        juggleKey = menu.AddHoldKey("Juggle Spiders", Key.None);
        juggleMode = menu.AddSelector("Juggle Mode", new[] { "Hold", "Toggle" }, 0);
        juggleRadius = menu.AddSlider("Juggle Radius", 100, 2000, 885);
        juggleCount = menu.AddSlider("Juggle Max Spiders", 1, 10, 5);

        // Auto control
        autoFollowToggle = menu.AddSwitcher("Auto Follow", true);
        autoFollowCount = menu.AddSlider("Auto Follow Count", 0, 15, 2);
        autoFollowRadius = menu.AddSlider("Auto Follow Radius", 100, 600, 300);

        autoChaseToggle = menu.AddSwitcher("Auto Chase", true);
        autoChaseRadius = menu.AddSlider("Auto Chase Radius", 800, 2000, 1200);

        autoSplitToggle = menu.AddSwitcher("Auto Split", true);
        autoSplitMax = menu.AddSlider("Auto Split Max per Target", 3, 20, 6);

        autoFarmToggle = menu.AddSwitcher("Auto Farm", false);
        autoFarmRadius = menu.AddSlider("Auto Farm Radius", 600, 2000, 1200);
        autoFarmCampRange = menu.AddSlider("Auto Farm Camp Range", 300, 900, 600);

        playerOverride = menu.AddSlider("Player Override (sec)", 0.5f, 5f, 3f);

        // Auto stack
        autoStackToggle = menu.AddSwitcher("Auto Stack by Key", true);
        stackKey = menu.AddHoldKey("Stack Key", Key.None);
        stackRadius = menu.AddSlider("Stack Max Distance", 2000, 6000, 4000);

        // Items
        autoSoulRingToggle = menu.AddSwitcher("Auto Soul Ring", true);
        smartBloodthornToggle = menu.AddSwitcher("Smart Bloodthorn", true);
        bloodthornRange = menu.AddSlider("Bloodthorn Range", 500, 1100, 900);
        bloodthornHPThreshold = menu.AddSlider("Bloodthorn HP Threshold (%)", 30, 100, 70);
        bloodthornDelay = menu.AddSlider("Bloodthorn Delay (ms)", 0, 500, 100);

        // Web helper
        webHelperToggle = menu.AddSwitcher("Show Web Points", true);
        showWebPointsOnlyAlt = menu.AddSwitcher("Web Points Only on ALT", false);
        webClickToCast = menu.AddSwitcher("Web Click to Cast", true);

        // Lane pull
        pullToggle = menu.AddSwitcher("Enable Pull", true);
        pullKey = menu.AddHoldKey("Pull Key", Key.None);
        pullMode = menu.AddSelector("Pull Mode", new[] { "Hold", "Toggle" }, 0);
        pullLaneCount = menu.AddSlider("Pull Lane Count", 1, 3, 2);
        pullShowLines = menu.AddSwitcher("Pull Show Lines", true);
        pullShowText = menu.AddSwitcher("Pull Show Text", true);
        }

        protected override void OnActivate()
        {
            mainToggle.ValueChanged += OnMainToggleChanged;
        }

        protected override void OnDeactivate()
        {
            mainToggle.ValueChanged -= OnMainToggleChanged;
            UpdateManager.DestroyIngameUpdate(OnUpdate);
        }

        private void OnMainToggleChanged(MenuSwitcher sender, SwitcherChangedEventArgs e)
        {
            if (e.Value)
            {
                UpdateManager.CreateIngameUpdate(100, OnUpdate);
            }
            else
            {
                UpdateManager.DestroyIngameUpdate(OnUpdate);
            }
        }

        private void OnUpdate()
        {
            broodmother = EntityManager.LocalHero;
            if (broodmother == null || broodmother.Name != "npc_dota_hero_broodmother") return;

            UpdateSpiders();
            CleanupPlayerOverride();

            if (juggleKey.Value) HandleJuggle();
            if (gatherKey.Value) GatherSpiders();
            if (autoFollowToggle.Value) AutoFollowSpiders();
            if (autoChaseToggle.Value) AutoChaseEnemies();
            if (autoSplitToggle.Value) AutoSplitAttack();
            if (autoFarmToggle.Value) AutoFarmCreeps();
            if (autoStackToggle.Value && stackKey.Value) StackCamps();
            if (pullToggle.Value && pullKey.Value) LanePull();
            if (webHelperToggle.Value) WebHelper();
            if (autoSoulRingToggle.Value) AutoSoulRing();
            if (smartBloodthornToggle.Value) SmartBloodthorn();
        }

        private void OnDraw()
        {
            if (!showPanelToggle.Value) return;

            // Draw panel
            // TODO: Implement panel drawing
        }

        private void UpdateSpiders()
        {
            if (GameManager.RawGameTime - lastSpiderCacheTime > SpiderCacheTtl)
            {
                spiders.Clear();
                var allUnits = EntityManager.GetEntities<Unit>();
                foreach (var unit in allUnits)
                {
                    if (unit.IsValid && unit.IsAlive && unit.Name == "npc_dota_broodmother_spiderling" && unit.IsControllableByPlayer(broodmother.Player.Id))
                    {
                        spiders.Add(unit);
                    }
                }
                lastSpiderCacheTime = GameManager.RawGameTime;
            }
        }

        private void CleanupPlayerOverride()
        {
            var now = GameManager.RawGameTime;
            var toRemove = new List<Unit>();
            foreach (var kvp in playerOverrideUntil)
            {
                if (now >= kvp.Value)
                {
                    toRemove.Add(kvp.Key);
                }
            }
            foreach (var unit in toRemove)
            {
                playerOverrideUntil.Remove(unit);
            }
        }

        private bool IsUnderPlayerOverride(Unit unit)
        {
            return playerOverrideUntil.ContainsKey(unit) && GameManager.RawGameTime < playerOverrideUntil[unit];
        }

        private List<Unit> GetControllableSpiders()
        {
            return spiders.Where(s => !IsUnderPlayerOverride(s)).ToList();
        }

        private void HandleJuggle()
        {
            if (juggleMode.Value == "Hold") // Hold
            {
                juggling = true;
                juggleWasDown = true;
            }
            else // Toggle
            {
                if (!juggleWasDown)
                {
                    juggleToggleActive = !juggleToggleActive;
                    juggleWasDown = true;
                }
                juggling = juggleToggleActive;
            }

            if (juggling)
            {
                JuggleSpiders();
            }
            else
            {
                juggleWasDown = false;
            }
        }

        private void GatherSpiders()
        {
            if (GameManager.RawGameTime - lastGatherTime < gatherDelay.Value / 1000f) return;

            var cursorPos = GameManager.MousePosition;
            foreach (var spider in spiders)
            {
                if (CanIssueOrder(spider, OrderIntervalFollow))
                {
                    spider.Move(cursorPos);
                    lastOrderTime[spider] = GameManager.RawGameTime;
                }
            }
            lastGatherTime = GameManager.RawGameTime;
            lastGatherPos = cursorPos;
        }

        private void JuggleSpiders()
        {
            var controllable = GetControllableSpiders();
            var count = Math.Min((int)juggleCount.Value, controllable.Count);
            var selected = controllable.Take(count).ToList();

            foreach (var spider in selected)
            {
                if (!jugglePositions.ContainsKey(spider))
                {
                    jugglePositions[spider] = spider.Position;
                }

                var targetPos = jugglePositions[spider];
                if (spider.Distance2D(targetPos) > JuggleReissueDistance && CanIssueOrder(spider, OrderIntervalJuggle))
                {
                    var angle = random.NextDouble() * 2 * Math.PI;
                    var dist = random.Next(100, (int)juggleRadius.Value);
                    var offset = new Vector3((float)(Math.Cos(angle) * dist), (float)(Math.Sin(angle) * dist), 0);
                    var newPos = broodmother.Position + offset;
                    spider.Move(newPos);
                    jugglePositions[spider] = newPos;
                    lastOrderTime[spider] = GameManager.RawGameTime;
                }
            }
        }

        private void AutoFollowSpiders()
        {
            var controllable = GetControllableSpiders();
            var enemies = EntityManager.GetEntities<Hero>().Where(h => h.IsValid && h.IsAlive && h.IsEnemy(broodmother) && h.Distance2D(broodmother) < 1200).ToList();
            if (enemies.Any()) return;

            var freeSpiders = controllable.Where(s => !chaseLastOrder.ContainsKey(s) && !splitTarget.ContainsKey(s) && !farmLastOrder.ContainsKey(s)).ToList();
            var count = Math.Min((int)autoFollowCount.Value, freeSpiders.Count);
            var selected = freeSpiders.Take(count).ToList();

            foreach (var spider in selected)
            {
                var interval = spider.Distance2D(broodmother) > (autoFollowRadius.Value == 0 ? 300 : autoFollowRadius.Value) * 2 ? OrderIntervalFar : OrderIntervalFollow;
                if (!followLastOrder.ContainsKey(spider) || GameManager.RawGameTime - followLastOrder[spider] > interval)
                {
                    var angle = random.NextDouble() * 2 * Math.PI;
                    var dist = random.Next(100, (int)autoFollowRadius.Value);
                    var offset = new Vector3((float)(Math.Cos(angle) * dist), (float)(Math.Sin(angle) * dist), 0);
                    var targetPos = broodmother.Position + offset;
                    spider.Move(targetPos);
                    followLastOrder[spider] = GameManager.RawGameTime;
                }
            }
        }

        private void AutoChaseEnemies()
        {
            var controllable = GetControllableSpiders();
            var radius = autoChaseRadius.Value;
            var enemies = EntityManager.GetEntities<Hero>().Where(h => h.IsValid && h.IsAlive && h.IsEnemy(broodmother) && h.Distance2D(broodmother) < radius).ToList();

            if (!enemies.Any())
            {
                chaseLastOrder.Clear();
                return;
            }

            foreach (var spider in controllable)
            {
                if (followLastOrder.ContainsKey(spider) || splitTarget.ContainsKey(spider)) continue;

                var closest = enemies.OrderBy(e => e.Distance2D(spider)).FirstOrDefault();
                if (closest != null && (!chaseLastOrder.ContainsKey(spider) || GameManager.RawGameTime - chaseLastOrder[spider] > OrderIntervalChase))
                {
                    spider.Attack(closest);
                    chaseLastOrder[spider] = GameManager.RawGameTime;
                }
            }
        }

        private void AutoSplitAttack()
        {
            var controllable = GetControllableSpiders();
            var enemies = EntityManager.GetEntities<Hero>().Where(h => h.IsValid && h.IsAlive && h.IsEnemy(broodmother) && h.Distance2D(broodmother) < 1200).ToList();

            if (enemies.Count < 2)
            {
                splitTarget.Clear();
                return;
            }

            var targetCounts = new Dictionary<Unit, int>();
            foreach (var kvp in splitTarget)
            {
                if (kvp.Value != null)
                {
                    if (targetCounts.ContainsKey(kvp.Value))
                    {
                        targetCounts[kvp.Value] += 1;
                    }
                    else
                    {
                        targetCounts[kvp.Value] = 1;
                    }
                }
            }

            var maxPerTarget = (int)autoSplitMax.Value;
            foreach (var spider in controllable)
            {
                if (followLastOrder.ContainsKey(spider)) continue;

                var currentTarget = splitTarget.ContainsKey(spider) ? splitTarget[spider] : null;
                var needNew = currentTarget == null || !currentTarget.IsValid || !currentTarget.IsAlive || (targetCounts.GetValueOrDefault(currentTarget) ?? 0) > maxPerTarget;

                if (needNew)
                {
                    var bestTarget = enemies.Where(e => (targetCounts.GetValueOrDefault(e) ?? 0) < maxPerTarget)
                                           .OrderBy(e => targetCounts.GetValueOrDefault(e) ?? 0)
                                           .FirstOrDefault();
                    if (bestTarget != null)
                    {
                        splitTarget[spider] = bestTarget;
                        targetCounts[bestTarget] = (targetCounts.GetValueOrDefault(bestTarget) ?? 0) + 1;
                        spider.Attack(bestTarget);
                    }
                }
            }
        }

        private void AutoFarmCreeps()
        {
            var controllable = GetControllableSpiders();
            if (!controllable.Any()) return;

            var enemies = EntityManager.GetEntities<Hero>().Where(h => h.IsValid && h.IsAlive && h.IsEnemy(broodmother) && h.Distance2D(broodmother) < 1200).ToList();
            if (enemies.Any()) return;

            var creeps = EntityManager.GetEntities<Unit>().Where(u => u.IsValid && u.IsAlive && u.IsEnemy(broodmother) && u.UnitType == UnitType.Creep && !u.IsAncient).ToList();
            var radius = autoFarmRadius.Value;

            foreach (var spider in controllable)
            {
                if (followLastOrder.ContainsKey(spider) || chaseLastOrder.ContainsKey(spider) || splitTarget.ContainsKey(spider)) continue;

                var target = creeps.Where(c => c.Distance2D(spider) < radius)
                                 .OrderBy(c => c.Distance2D(spider))
                                 .FirstOrDefault();
                if (target != null && (!farmLastOrder.ContainsKey(spider) || GameManager.RawGameTime - farmLastOrder[spider] > OrderIntervalFarm))
                {
                    spider.Attack(target);
                    farmLastOrder[spider] = GameManager.RawGameTime;
                }
            }
        }

        private void StackCamps()
        {
            // TODO: Implement stacking logic
        }

        private void LanePull()
        {
            // TODO: Implement lane pull
        }

        private void WebHelper()
        {
            // TODO: Implement web helper
        }

        private void AutoSoulRing()
        {
            var soulRing = broodmother.GetItemById(AbilityId.item_soul_ring);
            if (soulRing != null && soulRing.IsReady)
            {
                var spawnSpiderlings = broodmother.GetAbilityById(AbilityId.broodmother_spawn_spiderlings);
                if (spawnSpiderlings != null && spawnSpiderlings.IsInAbilityPhase)
                {
                    soulRing.UseAbility();
                }
            }
        }

        private void SmartBloodthorn()
        {
            var bloodthorn = broodmother.GetItemById(AbilityId.item_bloodthorn);
            if (bloodthorn == null || !bloodthorn.CanBeCasted()) return;

            var range = bloodthornRange.Value;
            var hpThreshold = bloodthornHPThreshold.Value;
            var delay = bloodthornDelay.Value;

            var enemies = EntityManager.GetEntities<Hero>().Where(h => h.IsValid && h.IsAlive && h.IsEnemy(broodmother) && h.Distance2D(broodmother) < range).ToList();
            foreach (var enemy in enemies)
            {
                if (enemy.HealthPercent() < hpThreshold)
                {
                    // Check for Manta
                    var manta = enemy.GetItemById(AbilityId.item_manta);
                    if (manta != null && manta.Cooldown == 0)
                    {
                        // Delay for Manta
                        Task.Delay((int)delay).ContinueWith(_ => bloodthorn.UseAbility(enemy));
                    }
                    else
                    {
                        bloodthorn.UseAbility(enemy);
                    }
                    break;
                }
            }
        }

        private bool CanIssueOrder(Unit unit, float interval)
        {
            return !lastOrderTime.ContainsKey(unit) || GameManager.RawGameTime - lastOrderTime[unit] > interval;
        }
    }
}