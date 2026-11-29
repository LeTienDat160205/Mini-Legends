using System.Collections.Generic;
using UnityEngine;

// Independent inventory and purchasing for AI champions. The player shop is never opened.
[RequireComponent(typeof(Stat), typeof(Level_Gold), typeof(TeamMember))]
public class AIEquipment : MonoBehaviour
{
    [SerializeField, Min(1)] private int capacity = 4;
    [SerializeField, Min(0.2f)] private float shoppingInterval = 2f;

    private readonly List<ItemData> owned = new List<ItemData>();
    private readonly List<int> tiers = new List<int>();
    private Stat stat;
    private Level_Gold wallet;
    private TeamMember member;
    private ShopManager shop;
    private float nextShoppingTime;

    public int OwnedCount => owned.Count;
    public void RestoreItem(ItemData item, int tier)
    {
        if (item == null || tier < 0 || tier >= item.TierCount || owned.Count >= capacity) return;
        owned.Add(item);
        tiers.Add(tier);
    }
    public ItemData GetItem(int index) => index >= 0 && index < owned.Count ? owned[index] : null;
    public int GetTier(int index) => index >= 0 && index < tiers.Count ? tiers[index] : -1;
    public Sprite GetIcon(int index)
    {
        ItemData item = GetItem(index);
        return item != null ? item.GetTier(GetTier(index)).icon : null;
    }

    private void Awake()
    {
        stat = GetComponent<Stat>();
        wallet = GetComponent<Level_Gold>();
        member = GetComponent<TeamMember>();
    }

    private void Update()
    {
        if (member.CurrentHeart <= 0f || Time.time < nextShoppingTime) return;
        nextShoppingTime = Time.time + shoppingInterval;
        if (shop == null) shop = FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        if (shop == null || shop.AvailableItems == null) return;

        ItemData best = null;
        int bestSlot = -1, bestTier = 0;
        float bestScore = 0f;
        foreach (ItemData item in shop.AvailableItems)
        {
            if (item == null) continue;
            int slot = owned.IndexOf(item);
            if (slot < 0 && owned.Count >= capacity) continue;
            int tierIndex = slot >= 0 ? tiers[slot] + 1 : 0;
            if (tierIndex >= item.TierCount) continue;
            ItemTier tier = item.GetTier(tierIndex);
            if (tier.gold > wallet.CurrentGold) continue;
            ItemTier previous = slot >= 0 ? item.GetTier(tiers[slot]) : null;
            float score = Utility(tier, previous) / Mathf.Max(100f, tier.gold);
            if (slot >= 0) score *= 1.12f; // Finish an existing item when gains are comparable.
            if (score <= bestScore) continue;
            best = item;
            bestSlot = slot;
            bestTier = tierIndex;
            bestScore = score;
        }
        if (best == null) return;
        ItemTier purchased = best.GetTier(bestTier);
        if (!wallet.TrySpendGold(purchased.gold)) return;
        ItemTier old = bestSlot >= 0 ? best.GetTier(tiers[bestSlot]) : null;
        float attack = purchased.attack - (old != null ? old.attack : 0f);
        float attackSpeed = purchased.attackSpeed - (old != null ? old.attackSpeed : 0f);
        float range = purchased.attackRange - (old != null ? old.attackRange : 0f);
        float health = purchased.heart - (old != null ? old.heart : 0f);
        float defense = purchased.defend - (old != null ? old.defend : 0f);
        float speed = purchased.speed - (old != null ? old.speed : 0f);
        stat.AddBonus(attack, attackSpeed, range, health, defense, speed);
        if (health > 0f) member.ApplyLevelUpHeart(health);
        if (bestSlot >= 0) tiers[bestSlot] = bestTier;
        else { owned.Add(best); tiers.Add(bestTier); }
    }

    private float Utility(ItemTier tier, ItemTier old)
    {
        float attack = tier.attack - (old != null ? old.attack : 0f);
        float attackSpeed = tier.attackSpeed - (old != null ? old.attackSpeed : 0f);
        float range = tier.attackRange - (old != null ? old.attackRange : 0f);
        float defense = tier.defend - (old != null ? old.defend : 0f);
        float health = tier.heart - (old != null ? old.heart : 0f);
        float speed = tier.speed - (old != null ? old.speed : 0f);
        if (GetComponent<FootSoldier>() != null)
            return attack * 2f + attackSpeed * 300f + range * 220f + defense * .3f + health * .12f + speed * 130f;
        if (GetComponent<GoblinScout>() != null)
            return attack * 1.3f + attackSpeed * 260f + range * 80f + defense * .75f + health * .22f + speed * 230f;
        return attack * 1.7f + attackSpeed * 170f + range * 70f + defense * .65f + health * .18f + speed * 190f;
    }
}
