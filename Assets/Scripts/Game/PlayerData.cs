using System;
using System.Collections.Generic;

[Serializable]
public class MatchRecord
{
    public string Map;
    public bool Win;
    public int Minutes;
    public string Date;
}

[Serializable]
public class PlayerData
{
    public string Nickname = "";

    // статистика (показывается в окне Statistics)
    public float HoursPlayed = 0f;
    public int Wins = 0;
    public int Losses = 0;
    public List<MatchRecord> Matches = new List<MatchRecord>();

    public void AddMatch(string map, bool win, int minutes, string date)
    {
        if (Matches == null) Matches = new List<MatchRecord>();
        Matches.Insert(0, new MatchRecord { Map = map, Win = win, Minutes = minutes, Date = date });
        if (Matches.Count > 10) Matches.RemoveAt(Matches.Count - 1);
    }
}
