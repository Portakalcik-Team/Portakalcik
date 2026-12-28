using UnityEngine;
using TMPro;

public class Map2_Round : MonoBehaviour
{
    // the two HUD texts and the end screen
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Map2_GameOver gameOver;

    // what the exit pays (design document, level 2)
    [SerializeField] private int finishPoints = 700;
    [SerializeField] private int pointsPerOrange = 20;    // for every orange still in the bag
    [SerializeField] private int parTime = 180;           // seconds; faster than this = a bonus
    [SerializeField] private int pointsPerSecond = 3;     // for every second under the par time

    private int score;      // points this round
    private float clock;    // seconds since the start: no time limit, it only counts
    private bool over;      // true once the round has ended

    public int Score { get { return score; } }   // level transition (Map2_LevelFlow) reads it

    void Update()
    {
        if (over) return;   // ended: nothing changes any more
        clock += Time.deltaTime;
        ShowHud();
    }

    // a dying monster calls this
    public void AddPoints(int points)
    {
        if (over) return;
        score += points;
    }

    // the exit calls this
    public void ExitReached(int oranges)
    {
        if (over) return;
        int monsters = score;
        int left = oranges * pointsPerOrange;
        int time = Mathf.Max(0, parTime - Mathf.FloorToInt(clock)) * pointsPerSecond;
        score += finishPoints + left + time;
        ShowHud();
        if (Map2_LevelFlow.Current != null) { over = true; Map2_LevelFlow.ExitReached(); return; }   // fall to the next map
        EndRound("Map 2 complete!<size=36>\nFinish +" + finishPoints + "   Monsters +" + monsters
            + "\n" + oranges + " oranges x " + pointsPerOrange + " = +" + left + "   Time +" + time + "</size>", true);
    }

    // Map2_PlayerHealth calls this: only the monster points stay
    public void PlayerDied()
    {
        if (Map2_LevelFlow.Current != null) { over = true; Map2_LevelFlow.PlayerDied(); return; }   // back one level, with the penalty
        EndRound("You died", false);
    }

    void EndRound(string message, bool won)
    {
        if (over) return;
        over = true;
        gameOver.Show(message, score, won);   // first the end screen...
        Time.timeScale = 0f;             // ...then stop the world (no panel = no frozen game)
    }

    // write both numbers on the screen
    void ShowHud()
    {
        scoreText.text = "Score " + score;
        int seconds = Mathf.FloorToInt(clock);
        int minutes = seconds / 60;
        timeText.text = minutes + ":" + (seconds % 60).ToString("00");
    }
}
