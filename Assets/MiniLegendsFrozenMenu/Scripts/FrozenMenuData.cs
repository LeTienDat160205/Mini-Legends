using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Mini Legends/Frozen Menu Database", fileName = "FrozenMenuDatabase")]
public class FrozenMenuData : ScriptableObject
{
    [Serializable]
    public class ChampionEntry
    {
        public ChampionData champion;
        [TextArea(2, 5)] public string overview;
        [TextArea(2, 5)] public string basicAttack;
        [TextArea(2, 5)] public string skillQ;
        [TextArea(2, 5)] public string skillE;
        public float basicAttackMultiplier = 1f;
        public float qMultiplier = 1f;
        public float eMultiplier = 1f;
        public float qCooldown = 5f;
        public float eCooldown = 8f;
        public Sprite[] idleFrames;
        public Sprite[] attackFrames;
        public Sprite[] qFrames;
        public Sprite[] eFrames;
        [Range(1f, 30f)] public float previewFramesPerSecond = 8f;
    }

    public List<ChampionEntry> champions = new List<ChampionEntry>();
    public List<ItemData> items = new List<ItemData>();
}
