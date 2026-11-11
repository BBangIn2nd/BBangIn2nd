#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Key._01.Scripts.Item;
using Key._01.Scripts.MonsterTaxi;
using Key._01.Scripts.Player;
using Key._01.Scripts.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class DaytimeValidation {
    [Serializable]
    private class FogSnapshot {
        public List<ShadowReveal.ProgressEntry> cells;
        public List<RevealPainter.ProgressEntry> paint;
    }

    [MenuItem("Bbang/Validate Daytime Logic")]
    public static void RunMenu() => Debug.Log($"DaytimeValidation: {Run()} checks passed.");

    public static int Run() {
        int checks = 0;
        var oldManager = GameManager.Instance;
        var oldDiscovery = ItemDiscovery.Instance;
        var oldSkills = PlayerSkillLevel.GetProgress();
        var oldCells = ShadowReveal.GetProgress();
        var oldPaint = RevealPainter.GetProgress();
        float oldTimeScale = Time.timeScale;
        var objects = new List<Object>();
        try {
            GameObject managerObject = MakeInactive("Validation Manager", objects);
            var manager = managerObject.AddComponent<GameManager>();
            SetAutoProperty(typeof(GameManager), "Instance", null, manager);
            var inventory = managerObject.AddComponent<PlayerInventory>();
            SetAutoProperty(typeof(GameManager), "Inventory", manager, inventory);
            var discovery = MakeInactive("Validation Discovery", objects).AddComponent<ItemDiscovery>();
            SetAutoProperty(typeof(ItemDiscovery), "Instance", null, discovery);

            var item = ScriptableObject.CreateInstance<ItemSO>();
            objects.Add(item);
            item.itemID = 912301;
            item.itemName = "검증 재료";
            inventory.ResetInventory(777);
            Check(inventory.AddItem(item, 3), "Initial collection failed", ref checks);
            inventory.StoreBag();
            Check(inventory.AddItem(item, 2), "Outing bag collection failed", ref checks);

            GameObject playerObject = MakeInactive("Validation Player", objects);
            var player = playerObject.AddComponent<Player>();
            Invoke(player, "Awake");
            var skill = player.GetComponent<PlayerSkillLevel>();
            skill.LevelUp(item);
            GameObject deathObject = MakeInactive("Validation Death UI", objects);
            var death = deathObject.AddComponent<DeathUI>();
            SetField(player, "deathUI", death);
            Invoke(player, "Dead");
            Check(inventory.InventoryDict.Count == 0, "Death did not clear the current bag", ref checks);
            Check(inventory.StorageDict.TryGetValue(item, out int stored) && stored == 3,
                "Death removed stored ingredients", ref checks);
            Check(inventory.CurrentMoney == 777, "Death removed money", ref checks);
            Check(ItemDiscovery.EnsureInstance().IsDiscovered(item.itemID), "Death removed compendium progress", ref checks);
            Check(skill.GetSkillLevel(item) == 1, "Death removed gathering proficiency", ref checks);
            Check(death.gameObject.activeSelf && manager.IsGamePaused, "Death recovery window was not shown", ref checks);
            manager.ResumeGame();

            for (int i = 0; i < skill.MaxLevel + 3; i++) skill.LevelUp(item);
            Check(skill.GetSkillLevel(item) == skill.MaxLevel && skill.IsMastered(item),
                "Proficiency did not stop at the existing cap", ref checks);
            var skills = PlayerSkillLevel.GetProgress();
            skills[item.itemID] = 0;
            Check(skill.IsMastered(item), "A returned proficiency snapshot mutated live progress", ref checks);
            skills[item.itemID] = skill.MaxLevel;
            PlayerSkillLevel.ResetProgress();
            Check(skill.GetSkillLevel(item) == 0, "New game did not reset proficiency", ref checks);
            PlayerSkillLevel.RestoreProgress(skills);
            var sameId = ScriptableObject.CreateInstance<ItemSO>();
            objects.Add(sameId);
            sameId.itemID = item.itemID;
            Check(skill.IsMastered(sameId), "Proficiency did not restore by stable item ID", ref checks);

            ShadowReveal.RestoreProgress(new[] { new ShadowReveal.ProgressEntry {
                key = "validation-map", cells = new List<Vector3Int> { new Vector3Int(1, 2, 0), new Vector3Int(90, 40, 0) }
            } });
            RevealPainter.RestoreProgress(new[] { new RevealPainter.ProgressEntry {
                key = "validation-map", positions = new List<Vector3> { new Vector3(1, 2, 0), new Vector3(90, 40, 0) }
            } });
            var fog = new FogSnapshot { cells = ShadowReveal.GetProgress(), paint = RevealPainter.GetProgress() };
            string json = JsonUtility.ToJson(fog);
            fog.cells[0].cells.Clear();
            fog.paint[0].positions.Clear();
            Check(ShadowReveal.GetProgress()[0].cells.Count == 2, "Tile fog snapshot exposed mutable live progress", ref checks);
            Check(RevealPainter.GetProgress()[0].positions.Count == 2, "Paint fog snapshot exposed mutable live progress", ref checks);
            fog = JsonUtility.FromJson<FogSnapshot>(json);
            ShadowReveal.ResetProgress();
            RevealPainter.ResetProgress();
            ShadowReveal.RestoreProgress(fog.cells);
            RevealPainter.RestoreProgress(fog.paint);
            Check(ShadowReveal.GetProgress()[0].cells.Contains(new Vector3Int(90, 40, 0)),
                "Tile fog did not survive JSON round trip", ref checks);
            Check(RevealPainter.GetProgress()[0].positions.Count == 2
                && RevealPainter.GetProgress()[0].positions[1] == new Vector3(90, 40, 0),
                "Paint fog added unvisited path positions during restore", ref checks);
            var shadow = playerObject.AddComponent<ShadowReveal>();
            SetField(shadow, "hasPreviousCell", true);
            shadow.ResetTrail();
            Check(!(bool)GetField(shadow, "hasPreviousCell"), "Taxi reset retained the old tile trail", ref checks);
            var painter = playerObject.AddComponent<RevealPainter>();
            SetField(painter, "hasPreviousPosition", true);
            painter.ResetTrail();
            Check(!(bool)GetField(painter, "hasPreviousPosition"), "Taxi reset retained the old painted trail", ref checks);

            var taxi = MakeInactive("Validation Taxi", objects).AddComponent<MonsterTaxi>();
            var taxiData = ScriptableObject.CreateInstance<MonsterTaxiData>();
            objects.Add(taxiData);
            SetField(taxi, "data", taxiData);
            taxiData.paymentType = MonsterTaxiPaymentType.Money;
            taxiData.price = 100;
            inventory.CurrentMoney = 99;
            Check(!(bool)Invoke(taxi, "PayCost", inventory) && inventory.CurrentMoney == 99,
                "Unaffordable taxi changed money", ref checks);
            inventory.CurrentMoney = 100;
            Check((bool)Invoke(taxi, "PayCost", inventory) && inventory.CurrentMoney == 0,
                "Taxi did not charge exactly its SO price", ref checks);
            taxiData.paymentType = MonsterTaxiPaymentType.Item;
            taxiData.requiredItem = item;
            taxiData.requiredItemCnt = 2;
            inventory.AddItem(item, 1);
            Check(!(bool)Invoke(taxi, "PayCost", inventory) && inventory.GetCount(item) == 1,
                "Unaffordable item taxi consumed a partial payment", ref checks);
            inventory.AddItem(item, 1);
            Check((bool)Invoke(taxi, "PayCost", inventory) && inventory.GetCount(item) == 0,
                "Item taxi did not consume its exact requested amount", ref checks);
            Check(inventory.StorageDict[item] == 3, "Taxi consumed restaurant storage instead of the outing bag", ref checks);

            var weapon = ScriptableObject.CreateInstance<HuntingWeaponSO>();
            objects.Add(weapon);
            weapon.weaponId = 912302;
            weapon.attackDamage = 37;
            weapon.attackCastTime = 0.45f;
            weapon.attackRange = new Vector2(2f, 1.25f);
            int basicDamage = player.AttackCompo.CurrentAttackDamage;
            SetAutoProperty(typeof(GameManager), "IsGameStarted", manager, true);
            SetAutoProperty(typeof(GameManager), "Phase", manager, DailyPhase.Exploration);
            Check(manager.TryEquipHuntingWeapon(weapon), "Outdoor weapon could not be acquired", ref checks);
            Check(player.AttackCompo.CurrentAttackDamage == 37
                && player.AttackCompo.CurrentAttackRange == weapon.attackRange
                && Mathf.Approximately(player.AttackCompo.CurrentAttackCastTime, 0.45f),
                "Player attack did not use the equipped weapon SO", ref checks);
            Check(!manager.TryEquipHuntingWeapon(weapon), "Acquiring a second weapon overwrote the equipped weapon", ref checks);
            SetAutoProperty(typeof(GameManager), "Phase", manager, DailyPhase.Preparation);
            Check(manager.StoreHuntingWeapon() && manager.StoredHuntingWeapon == weapon
                && manager.EquippedHuntingWeapon == null, "Preparation did not store the equipped weapon", ref checks);
            Check(player.AttackCompo.CurrentAttackDamage == basicDamage,
                "Storing a weapon did not restore the original basic attack", ref checks);
            var secondWeapon = ScriptableObject.CreateInstance<HuntingWeaponSO>();
            objects.Add(secondWeapon);
            secondWeapon.weaponId = 912303;
            SetAutoProperty(typeof(GameManager), "Phase", manager, DailyPhase.Exploration);
            manager.TryEquipHuntingWeapon(secondWeapon);
            SetAutoProperty(typeof(GameManager), "Phase", manager, DailyPhase.Preparation);
            Check(!manager.StoreHuntingWeapon() && manager.StoredHuntingWeapon == weapon
                && manager.EquippedHuntingWeapon == secondWeapon, "Weapon storage exceeded one slot or destroyed a weapon", ref checks);
            Check(!manager.TakeStoredHuntingWeapon(), "Retrieving storage overwrote the equipped weapon", ref checks);
            SetAutoProperty(typeof(GameManager), "EquippedHuntingWeapon", manager, null);
            Check(manager.TakeStoredHuntingWeapon() && manager.EquippedHuntingWeapon == weapon
                && manager.StoredHuntingWeapon == null, "Stored weapon could not be retrieved", ref checks);

            // Exercise the real spatial interaction path with the legacy scene filter (triggers disabled).
            SetAutoProperty(typeof(GameManager), "EquippedHuntingWeapon", manager, null);
            SetAutoProperty(typeof(GameManager), "Phase", manager, DailyPhase.Exploration);
            SetAutoProperty(typeof(PlayerHealth), "CurrentHealth", player.HealthCompo, 100);
            Invoke(player.InteractCompo, "Awake");
            var queryObject = MakeInactive("Validation Interaction Area", objects);
            queryObject.transform.position = new Vector3(10000, 10000, 0);
            var query = queryObject.AddComponent<CircleCollider2D>();
            query.radius = 1f;
            query.isTrigger = true;
            queryObject.SetActive(true);
            SetField(player.InteractCompo, "interactionCollider", query);
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer < 0) layer = 0;
            SetField(player.InteractCompo, "whatIsItem", new ContactFilter2D {
                useLayerMask = true, layerMask = 1 << layer, useTriggers = false
            });
            var pickupObject = MakeInactive("Validation Trigger Weapon", objects);
            pickupObject.transform.position = queryObject.transform.position;
            pickupObject.layer = layer;
            var pickupCollider = pickupObject.AddComponent<CircleCollider2D>();
            pickupCollider.isTrigger = true;
            var pickup = pickupObject.AddComponent<HuntingWeaponPickup>();
            SetField(pickup, "weapon", weapon);
            pickupObject.SetActive(true);
            Physics2D.SyncTransforms();
            player.InteractCompo.OnInteractKeyPressed();
            Check(manager.EquippedHuntingWeapon == weapon && !pickupObject.activeSelf,
                "Real interaction query failed to collect a trigger weapon", ref checks);
            return checks;
        }
        finally {
            SetAutoProperty(typeof(GameManager), "Instance", null, oldManager);
            SetAutoProperty(typeof(ItemDiscovery), "Instance", null, oldDiscovery);
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null) Object.DestroyImmediate(objects[i]);
            PlayerSkillLevel.RestoreProgress(oldSkills);
            ShadowReveal.RestoreProgress(oldCells);
            RevealPainter.RestoreProgress(oldPaint);
            Time.timeScale = oldTimeScale;
        }
    }

    private static GameObject MakeInactive(string name, List<Object> objects) {
        var gameObject = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
        gameObject.SetActive(false);
        objects.Add(gameObject);
        return gameObject;
    }
    private static void Check(bool condition, string message, ref int checks) {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
    private static object Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    private static object GetField(object target, string name) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void SetAutoProperty(Type type, string name, object target, object value) =>
        type.GetField("<" + name + ">k__BackingField", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(target, value);
}
#endif
