public class RunStats
{
    public float time;
    public int kills;
    public int nearMisses;
    public int perfectDodges;
    public int crits;
    public float maxHit;
    public float damageTaken;
    public int dashes;
    public int hitsTaken;

    public string TimeText
    {
        get
        {
            int s = (int)time;
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
