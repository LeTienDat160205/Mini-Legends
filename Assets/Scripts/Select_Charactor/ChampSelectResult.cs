public static class ChampSelectResult
{
    public static ChampionData PickedChampion;
    public static Team PickedTeam = Team.Blue;
    public static int PickedSlotIndex;
    public static ChampionData[] BlueTeam;
    public static ChampionData[] RedTeam;

    public static void SetRoster(ChampionData[] blue, ChampionData[] red)
    {
        BlueTeam = (ChampionData[])blue.Clone();
        RedTeam = (ChampionData[])red.Clone();
    }

    public static void SetPicked(ChampionData champion, Team team, int slotIndex)
    {
        PickedChampion = champion;
        PickedTeam = team;
        PickedSlotIndex = slotIndex;
    }
}
