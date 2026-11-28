using UnityEngine;

public class Stat : MonoBehaviour
{
    [SerializeField] private CharacterStatData data;
    private Level_Gold progression;
    public CharacterStatData Data => data;
    private int LevelsGained => progression != null ? Mathf.Max(0, progression.currentLevel - 1) : 0;

    // Bonus từ trang bị. Không ghi vào CharacterStatData (ScriptableObject dùng chung).
    private float bAtk, bAtkSpd, bRange, bHeart, bDef, bSpd;
    public float BonusSpeed => bSpd;
    public float BonusHeart => bHeart;
    public event System.Action Changed;

    private void Awake()
    {
        progression = GetComponent<Level_Gold>();
    }

    public void AddBonus(float atk, float atkSpd, float range, float heart, float def, float spd)
    {
        bAtk += atk; bAtkSpd += atkSpd; bRange += range;
        bHeart += heart; bDef += def; bSpd += spd;
        Changed?.Invoke();
    }

    public float Attack => (data != null ? data.attack + data.atkPerLevel * LevelsGained : 0f) + bAtk;
    public float AttackSpeed => (data != null ? data.attackSpeed + data.atkSpdPerLevel * LevelsGained : 0f) + bAtkSpd;
    public float AttackRange => (data != null ? data.attackRange : 0f) + bRange;
    public float Defend => (data != null ? data.defend + data.defPerLevel * LevelsGained : 0f) + bDef;
    public float Heart => (data != null ? data.heart + data.hpPerLevel * LevelsGained : 0f) + bHeart;
    public float Speed => (data != null ? data.speed : 0f) + bSpd;
}