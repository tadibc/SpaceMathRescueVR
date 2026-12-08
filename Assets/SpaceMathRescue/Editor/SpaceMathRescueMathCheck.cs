using System.IO;
using System.Text;
using SpaceMathRescue;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: Space Math Rescue > Test: Check Maths (all grades)
/// Generates many questions for every grade and level in both languages, checks them
/// (answer among the choices, no duplicate labels, no negatives where they don't belong, crystal rounds solvable)
/// and writes examples to Assets/SpaceMathRescue/Generated/MathSamples.txt so a teacher can review them.
/// </summary>
public static class SpaceMathRescueMathCheck
{
    [MenuItem("Space Math Rescue/Test: Check Maths (all grades)", false, 22)]
    public static void Run()
    {
        var keep = SMRLoc.Current;
        bool hadChoice = SMRLoc.HasSavedChoice;
        var sb = new StringBuilder();
        int problems = 0;
        foreach (Lang lang in new[] { Lang.English, Lang.Finnish })
        {
            SMRLoc.Set(lang);
            sb.AppendLine("=============== " + lang + " ===============");
            for (int g = 1; g <= 6; g++)
            {
                sb.AppendLine();
                sb.AppendLine("######## GRADE " + g);
                for (int lv = 0; lv <= 3; lv++)
                {
                    sb.AppendLine("--- level " + lv);
                    for (int i = 0; i < 60; i++)
                    {
                        var q = MathProblems.MakeQuestion(g, lv);
                        var ch = MathProblems.Choices(q, g <= 2 ? 3 : 4);
                        problems += Check(q, ch, sb, g, lv);
                        if (i < 6)
                        {
                            var labels = new StringBuilder();
                            foreach (var c in ch) labels.Append("[" + MathProblems.Show(c, q.style) + "] ");
                            sb.AppendLine(q.text.Replace("\n", " / ") + "    " + labels + "   => " + q.solved.Replace("\n", " / "));
                            if (i == 0) sb.AppendLine("      hint: " + q.hint.Replace("\n", " / ") + "   | says: " + SMRSpeech.Clean(q.spoken));
                        }
                    }
                    for (int i = 0; i < 20; i++)
                    {
                        var cr = MathProblems.MakeCrystalRound(g, lv);
                        if (!MathProblems.CanMake(cr.crystals, cr.target)) { problems++; sb.AppendLine("!! crystal round cannot be solved: target " + cr.target); }
                        if (i == 0)
                        {
                            var l = new StringBuilder();
                            foreach (var c in cr.crystals) l.Append("<" + MathProblems.Show(c, cr.style) + "> ");
                            sb.AppendLine("   crystals: make " + MathProblems.Show(cr.target, cr.style) + " from " + l);
                        }
                        var rr = MathProblems.MakeRescueRound(g, lv);
                        var rc = MathProblems.RescueChoices(rr, 3);
                        if (!rc.Contains(rr.answer)) { problems++; sb.AppendLine("!! rescue answer missing: " + rr.question); }
                        if (rr.Total > 40) { problems++; sb.AppendLine("!! too many pups: " + rr.Total); }
                        if (i == 0) sb.AppendLine("   rescue: " + rr.question + "  (" + rr.story.Replace("\n", " ") + ")  choices " + string.Join(", ", rc) + "  => " + rr.answer);
                    }
                }
            }
        }
        SMRLoc.Set(keep);
        if (!hadChoice) { PlayerPrefs.DeleteKey("SMR_lang"); PlayerPrefs.Save(); }
        string dir = "Assets/SpaceMathRescue/Generated";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/SpaceMathRescue", "Generated");
        string path = dir + "/MathSamples.txt";
        File.WriteAllText(path, "Problems found: " + problems + "\n\n" + sb, Encoding.UTF8);
        AssetDatabase.ImportAsset(path);
        if (problems == 0) Debug.Log("[Space Math Rescue] Maths check passed for grades 1-6. Examples: " + path);
        else Debug.LogWarning("[Space Math Rescue] Maths check found " + problems + " problems. See " + path);
    }

    static int Check(MathQuestion q, System.Collections.Generic.List<int> ch, StringBuilder sb, int g, int lv)
    {
        int bad = 0;
        if (string.IsNullOrEmpty(q.text) || string.IsNullOrEmpty(q.hint) || string.IsNullOrEmpty(q.spoken)) { bad++; sb.AppendLine("!! empty text/hint/spoken: " + q.text); }
        if (!ch.Contains(q.answer)) { bad++; sb.AppendLine("!! answer not among choices: " + q.text); }
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var c in ch)
        {
            if (!seen.Add(MathProblems.Show(c, q.style))) { bad++; sb.AppendLine("!! duplicate choice label: " + q.text); }
            if (c < 0 && !q.allowNegative) { bad++; sb.AppendLine("!! negative choice: " + q.text); }
        }
        if (q.answer < 0 && !q.allowNegative) { bad++; sb.AppendLine("!! negative answer: " + q.text); }
        if (q.text.Contains("{") || q.hint.Contains("{")) { bad++; sb.AppendLine("!! unfilled placeholder: " + q.text + " | " + q.hint); }
        return bad;
    }
}
