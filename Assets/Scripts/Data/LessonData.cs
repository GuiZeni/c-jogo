using System;
using System.IO;
using UnityEngine;

[Serializable]
public class LessonsJsonRoot
{
    public LessonEntry[] lessons;
}

[Serializable]
public class LessonEntry
{
    public string slug;
    public string title;
    public string subtitle;
    public string icon;
    public QuestionEntry[] questions;
}

[Serializable]
public class ChoiceList
{
    public string[] items;
}

[Serializable]
public class QuestionEntry
{
    public string type;
    public string prompt;
    public string phrase;
    public ChoiceList choices;
    public int correct;
}

public static class LessonsRepository
{
    public static LessonsJsonRoot Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return DuoLessonsFallback.Create();
        try
        {
            var root = JsonUtility.FromJson<LessonsJsonRoot>(json);
            if (root == null)
                return DuoLessonsFallback.Create();
            Normalize(root);
            CoalesceLessonsFromFallback(root);
            if (!IsTrustworthyParse(root))
                return DuoLessonsFallback.Create();
            return root;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DuoLearn] Falha ao ler lessons.json: " + e.Message);
            return DuoLessonsFallback.Create();
        }
    }

    static bool IsTrustworthyParse(LessonsJsonRoot root)
    {
        if (root.lessons == null || root.lessons.Length < 1)
            return false;
        foreach (var le in root.lessons)
        {
            if (le == null || string.IsNullOrEmpty(le.slug))
                return false;
            if (string.IsNullOrEmpty(le.title))
                return false;
            if (!LessonQuestionsUsable(le))
                return false;
        }

        return true;
    }

    static void CoalesceLessonsFromFallback(LessonsJsonRoot root)
    {
        if (root?.lessons == null)
            return;
        LessonsJsonRoot fbRoot = null;
        for (var i = 0; i < root.lessons.Length; i++)
        {
            var le = root.lessons[i];
            if (le == null || string.IsNullOrEmpty(le.slug))
                continue;
            if (LessonQuestionsUsable(le))
                continue;
            if (fbRoot == null)
                fbRoot = DuoLessonsFallback.Create();
            var patch = FindLessonBySlug(fbRoot.lessons, le.slug);
            if (patch?.questions == null || patch.questions.Length == 0)
                continue;
            le.questions = patch.questions;
            if (string.IsNullOrEmpty(le.title))
                le.title = patch.title;
            if (string.IsNullOrEmpty(le.subtitle))
                le.subtitle = patch.subtitle;
            if (string.IsNullOrEmpty(le.icon))
                le.icon = patch.icon;
        }
    }

    static bool LessonQuestionsUsable(LessonEntry le)
    {
        if (le.questions == null || le.questions.Length == 0)
            return false;
        foreach (var q in le.questions)
        {
            if (q == null)
                return false;
            if (q.choices?.items == null || q.choices.items.Length < 2)
                return false;
        }

        return true;
    }

    static LessonEntry FindLessonBySlug(LessonEntry[] list, string slug)
    {
        if (list == null)
            return null;
        foreach (var x in list)
        {
            if (x != null && x.slug == slug)
                return x;
        }

        return null;
    }

    public static LessonEntry EnsureLessonPlayable(LessonEntry le)
    {
        if (le == null || string.IsNullOrEmpty(le.slug))
            return le;
        var needsMerge = !LessonQuestionsUsable(le);

        if (!needsMerge)
            return le;
        var fb = DuoLessonsFallback.Create();
        var patch = FindLessonBySlug(fb.lessons, le.slug);
        if (patch?.questions == null || patch.questions.Length == 0)
            return le;
        le.questions = patch.questions;
        if (string.IsNullOrEmpty(le.title))
            le.title = patch.title;
        if (string.IsNullOrEmpty(le.subtitle))
            le.subtitle = patch.subtitle;
        if (string.IsNullOrEmpty(le.icon))
            le.icon = patch.icon;
        return le;
    }

    static void Normalize(LessonsJsonRoot root)
    {
        if (root.lessons == null)
        {
            root.lessons = Array.Empty<LessonEntry>();
            return;
        }

        foreach (var le in root.lessons)
        {
            if (le.questions == null)
                continue;
            foreach (var q in le.questions)
            {
                if (q.choices == null)
                    q.choices = new ChoiceList { items = Array.Empty<string>() };
                else if (q.choices.items == null)
                    q.choices.items = Array.Empty<string>();
            }
        }
    }

    public static string ReadLessonsFileSync(string streamingPath)
    {
        if (streamingPath.Contains("://"))
            return null;
        try
        {
            return File.ReadAllText(streamingPath);
        }
        catch
        {
            return null;
        }
    }
}
