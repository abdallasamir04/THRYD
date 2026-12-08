using System.Globalization;
using System.Text;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>
/// Student login e-mails (Decisions 2 and 12): first.second@domain from the official full name, which is never modified.
/// Accents are dropped, apostrophes and hyphens inside a word are removed, anything else that is not an ASCII letter separates
/// words. Compound-name prefixes join the word(s) after them, at the start of the first and of the second component:
/// <list type="bullet">
/// <item>abd, abu, abo: joined with a following el / al and the word after it when there is one ("Abd El Rahman" → abdelrahman),
/// otherwise with the next word ("Abu Bakr" → abubakr).</item>
/// <item>abdel, abdul, abdal, el, al: joined with the next word ("Abdel Rahman" → abdelrahman, "El Sayed" → elsayed).</item>
/// <item>A prefix with no word after it stays as it is.</item>
/// </list>
/// No honorific removal (a staff rule) and no transliteration: a name that does not give two components needs an Admin decision.
/// Duplicates get the next free number (local2, local3…) through <see cref="LoginEmails.Unique"/>, against every existing account.
/// </summary>
public static class StudentLoginEmails
{
    public const int ComponentMaxLength = 30;

    private static readonly HashSet<string> JoinWithArticle = new(StringComparer.Ordinal) { "abd", "abu", "abo" };
    private static readonly HashSet<string> JoinWithNext = new(StringComparer.Ordinal) { "abdel", "abdul", "abdal", "el", "al" };
    private static readonly HashSet<string> Articles = new(StringComparer.Ordinal) { "el", "al" };

    /// <summary>The words of a name after normalisation (lower-case ASCII letters only).</summary>
    public static List<string> Words(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return [];
        var sb = new StringBuilder();
        foreach (var ch in fullName.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (ch is '\'' or '’' or '‘' or '`' or '-' or '‐' or '‑') continue; // inside a word: "Abdel-Rahman" → abdelrahman
            sb.Append(char.IsAsciiLetter(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>One name component starting at <paramref name="i"/>; returns it and the index after it.</summary>
    private static (string Component, int Next, bool Joined) Component(IReadOnlyList<string> w, int i)
    {
        var t = w[i];
        if (JoinWithArticle.Contains(t))
        {
            if (i + 2 < w.Count && Articles.Contains(w[i + 1])) return (t + w[i + 1] + w[i + 2], i + 3, true);
            if (i + 1 < w.Count) return (t + w[i + 1], i + 2, true);
        }
        else if (JoinWithNext.Contains(t) && i + 1 < w.Count) return (t + w[i + 1], i + 2, true);
        return (t, i + 1, false);
    }

    /// <summary>The local part ("first.second") of a name, or null when it does not give two components (needs review).</summary>
    public static string? LocalPart(string? fullName) => Plan(fullName).Local;

    /// <summary>The local part and whether a compound rule was applied.</summary>
    public static (string? Local, bool Compound) Plan(string? fullName)
    {
        var w = Words(fullName);
        if (w.Count < 2) return (null, false);
        var (first, next, j1) = Component(w, 0);
        if (next >= w.Count) return (null, j1);
        var (second, _, j2) = Component(w, next);
        static string Cap(string s) => s.Length <= ComponentMaxLength ? s : s[..ComponentMaxLength];
        return ($"{Cap(first)}.{Cap(second)}", j1 || j2);
    }
}
