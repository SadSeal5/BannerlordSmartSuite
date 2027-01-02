namespace BannerlordSmartSuite.SmartArena
{
    public static class ArenaEvaluator
    {
        public static bool ShouldNotifyTournament(bool hasTournament, int prizeValue, int minPrizeValue)
        {
            if (!hasTournament)
            {
                return false;
            }

            if (minPrizeValue <= 0)
            {
                return true;
            }

            return prizeValue >= minPrizeValue;
        }
    }
}
