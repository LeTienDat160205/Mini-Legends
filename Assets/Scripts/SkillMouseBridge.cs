using UnityEngine;
using UnityEngine.EventSystems;

// Click an ability icon to aim; left click the battlefield to cast.
// Right click or Escape cancels targeting. Keyboard Q/E still works.
public static class SkillMouseBridge
{
    private static SkillSlot.SkillType? selected;
    private static int selectFrame = -10;
    private static int processedFrame = -1;
    private static int castFrame = -1;
    private static SkillSlot.SkillType castType;
    private static int cancelFrame = -1;
    private static SkillSlot.SkillType cancelType;

    public static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    public static void Select(SkillSlot.SkillType skill)
    {
        if (HotkeysSettings.IsMenuOpen || SpawnArea.SpawnedPlayer == null) return;

        // Pressing an icon while a skill is already selected cancels that skill.
        // Click the desired icon again if switching from Q to E or vice versa.
        if (selected.HasValue)
        {
            cancelType = selected.Value;
            cancelFrame = Time.frameCount;
            selected = null;
            processedFrame = Time.frameCount;
            return;
        }

        selected = skill;
        selectFrame = Time.frameCount;
        processedFrame = Time.frameCount;
    }

    private static void ProcessInput()
    {
        if (processedFrame == Time.frameCount) return;
        processedFrame = Time.frameCount;
        if (!selected.HasValue) return;

        SkillSlot.SkillType skill = selected.Value;
        if (HotkeysSettings.IsMenuOpen ||
            Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
        {
            cancelFrame = Time.frameCount;
            cancelType = skill;
            selected = null;
            return;
        }

        if (Time.frameCount > selectFrame + 1 &&
            Input.GetMouseButtonDown(0) && !PointerOverUI())
        {
            castFrame = Time.frameCount;
            castType = skill;
            selected = null;
        }
    }

    public static bool Pressed(SkillSlot.SkillType skill)
    {
        ProcessInput();
        return selected == skill && Time.frameCount == selectFrame + 1;
    }

    public static bool Released(SkillSlot.SkillType skill)
    {
        ProcessInput();
        return castFrame == Time.frameCount && castType == skill;
    }

    public static bool Cancelled(SkillSlot.SkillType skill)
    {
        ProcessInput();
        return cancelFrame == Time.frameCount && cancelType == skill;
    }

    // Still targeting or about to cast on this frame: don't cancel on left click.
    public static bool IsTargeting(SkillSlot.SkillType skill)
    {
        ProcessInput();
        return selected == skill ||
               (castFrame == Time.frameCount && castType == skill);
    }

    public static bool BlockNormalAttack()
    {
        ProcessInput();
        return PointerOverUI() || castFrame == Time.frameCount;
    }
}
