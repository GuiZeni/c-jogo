using UnityEngine;

public static class ProgressPrefs
{
    const string KeyXp = "duo_xp";
    const string KeyStreak = "duo_streak";

    public static int Xp
    {
        get => PlayerPrefs.GetInt(KeyXp, 0);
        set
        {
            PlayerPrefs.SetInt(KeyXp, value);
            PlayerPrefs.Save();
        }
    }

    public static int Streak
    {
        get => PlayerPrefs.GetInt(KeyStreak, 0);
        set
        {
            PlayerPrefs.SetInt(KeyStreak, value);
            PlayerPrefs.Save();
        }
    }

    public static void ApplyLessonComplete(int questionCount)
    {
        Xp = Xp + questionCount * 10;
        Streak = Streak + 1;
    }
}
