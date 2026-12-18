using System.Globalization;
using System.Text;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>The values of one guardian record that the matching rules compare.</summary>
public sealed record GuardianMatchInput(
    int Id, string FullName, string? FullNameAr, string? Phone, string? Phone2, string? Email, string? NationalId, string? PassportNumber,
    string? Address, IReadOnlySet<int> StudentIds);

/// <summary>One rule that fired, in plain words for the reviewer.</summary>
public sealed record MatchReason(string Code, string Text, int Weight);

/// <summary>A conflict between the two records (shown to the reviewer; it never hides a proposal).</summary>
public sealed record MatchConflict(string Code, string Text);

public sealed record GuardianMatch(int AId, int BId, int Score, IReadOnlyList<MatchReason> Reasons, IReadOnlyList<MatchConflict> Conflicts)
{
    public string ReasonCodes => string.Join(";", Reasons.Select(r => r.Code));
}

/// <summary>
/// Possible-duplicate rules for guardian records (adapted from the Student Affairs Lab, where they were tested on synthetic
/// data). The weights and <see cref="Threshold"/> are detection sensitivity, not a policy: they only decide which pairs a
/// person is asked to look at. A pair becomes a proposal when its score reaches <see cref="Threshold"/>.
/// Identity numbers alone are enough; a shared phone or e-mail needs a similar name too; an identical name needs a second
/// sign (a shared student or the same address). Proposals are only suggestions: a person reviews every one.
/// </summary>
public static class GuardianMatching
{
    public const int Threshold = 50;
    public const double SimilarNameRatio = 0.80;

    public static readonly IReadOnlyDictionary<string, string> Texts = new Dictionary<string, string>
    {
        ["same-national-id"] = "Same national ID number",
        ["same-passport"] = "Same passport number",
        ["same-phone"] = "Same phone number",
        ["same-email"] = "Same e-mail address",
        ["same-name"] = "Same name",
        ["similar-name"] = "Similar name (spelling variant)",
        ["same-arabic-name"] = "Same Arabic name",
        ["shared-student"] = "Linked to the same student",
        ["same-address"] = "Same address",
        ["different-national-id"] = "Different national ID numbers",
        ["different-passport"] = "Different passport numbers",
    };

    /// <summary>Compares two records. Returns null when no rule reaches the threshold.</summary>
    public static GuardianMatch? Compare(GuardianMatchInput a, GuardianMatchInput b)
    {
        if (a.Id == b.Id) return null;
        if (a.Id > b.Id) (a, b) = (b, a);
        var reasons = new List<MatchReason>();
        var conflicts = new List<MatchConflict>();
        void R(string code, int weight) => reasons.Add(new MatchReason(code, Texts[code], weight));
        void C(string code) => conflicts.Add(new MatchConflict(code, Texts[code]));

        var nidA = IdClean(a.NationalId);
        var nidB = IdClean(b.NationalId);
        if (nidA is not null && nidB is not null) { if (nidA == nidB) R("same-national-id", 100); else C("different-national-id"); }
        var ppA = IdClean(a.PassportNumber);
        var ppB = IdClean(b.PassportNumber);
        if (ppA is not null && ppB is not null) { if (ppA == ppB) R("same-passport", 100); else C("different-passport"); }

        var nameA = NormalizeName(a.FullName);
        var nameB = NormalizeName(b.FullName);
        var arA = NormalizeName(a.FullNameAr);
        var arB = NormalizeName(b.FullNameAr);
        var sameName = nameA.Length > 0 && nameA == nameB;
        var sameArabic = arA.Length > 0 && arA == arB;
        var similar = !sameName && nameA.Length > 0 && nameB.Length > 0 && Similarity(nameA, nameB) >= SimilarNameRatio;
        var namesAlike = sameName || sameArabic || similar;

        var phonesA = Phones(a);
        var phonesB = Phones(b);
        var samePhone = phonesA.Overlaps(phonesB);
        var emailA = a.Email?.Trim().ToLowerInvariant();
        var sameEmail = !string.IsNullOrEmpty(emailA) && emailA == b.Email?.Trim().ToLowerInvariant();
        var sharedStudent = a.StudentIds.Overlaps(b.StudentIds);
        var addrA = NormalizeName(a.Address);
        var sameAddress = addrA.Length > 0 && addrA == NormalizeName(b.Address);

        if (samePhone && namesAlike) R("same-phone", 40);
        if (sameEmail && namesAlike) R("same-email", 40);
        if (sameName) R("same-name", 25);
        if (sameArabic) R("same-arabic-name", 25);
        if (similar && (samePhone || sameEmail || sharedStudent || reasons.Count > 0)) R("similar-name", 15);
        if (namesAlike && sharedStudent) R("shared-student", 30);
        if (namesAlike && sameAddress) R("same-address", 25);

        var score = reasons.Sum(r => r.Weight);
        return score >= Threshold ? new GuardianMatch(a.Id, b.Id, score, reasons, conflicts) : null;
    }

    /// <summary>All matching pairs in a set of records. Candidate pairs are found through shared keys, so the cost stays near linear.</summary>
    public static List<GuardianMatch> FindAll(IReadOnlyList<GuardianMatchInput> records)
    {
        var buckets = new Dictionary<string, List<GuardianMatchInput>>();
        void Add(string key, GuardianMatchInput r) { if (!buckets.TryGetValue(key, out var l)) buckets[key] = l = []; l.Add(r); }
        foreach (var r in records)
        {
            if (IdClean(r.NationalId) is { } nid) Add("n:" + nid, r);
            if (IdClean(r.PassportNumber) is { } pp) Add("p:" + pp, r);
            foreach (var ph in Phones(r)) Add("t:" + ph, r);
            if (r.Email?.Trim().ToLowerInvariant() is { Length: > 0 } e) Add("e:" + e, r);
            if (NormalizeName(r.FullName) is { Length: > 0 } n) Add("f:" + n, r);
            if (NormalizeName(r.FullNameAr) is { Length: > 0 } ar) Add("a:" + ar, r);
            foreach (var s in r.StudentIds) Add("s:" + s, r);
        }
        var seen = new HashSet<(int, int)>();
        var result = new List<GuardianMatch>();
        foreach (var bucket in buckets.Values.Where(b => b.Count is > 1 and <= 50))
            for (var i = 0; i < bucket.Count; i++)
                for (var j = i + 1; j < bucket.Count; j++)
                {
                    var (x, y) = bucket[i].Id < bucket[j].Id ? (bucket[i], bucket[j]) : (bucket[j], bucket[i]);
                    if (!seen.Add((x.Id, y.Id))) continue;
                    if (Compare(x, y) is { } m) result.Add(m);
                }
        return result.OrderBy(m => m.AId).ThenBy(m => m.BId).ToList();
    }

    /// <summary>Letters and digits only, upper case (identity numbers typed with spaces or dashes compare equal).</summary>
    public static string? IdClean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value) if (char.IsAsciiLetterOrDigit(ch)) sb.Append(char.ToUpperInvariant(ch));
        return sb.Length == 0 ? null : sb.ToString();
    }

    private static HashSet<string> Phones(GuardianMatchInput r) =>
        new[] { SaText.Digits(r.Phone), SaText.Digits(r.Phone2) }.Where(p => p.Length >= 7).ToHashSet();

    /// <summary>
    /// Lower case, no accents, no punctuation, single spaces; Arabic letter variants folded (أ إ آ → ا, ة → ه, ى → ي, no
    /// tatweel or diacritics), so spelling variants of the same name compare equal or close.
    /// </summary>
    public static string NormalizeName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var space = false;
        foreach (var ch in decomposed)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark) continue;
            if (ch is >= 'ً' and <= 'ٟ' or 'ـ' or 'ٰ') continue; // Arabic diacritics, tatweel
            var c = ch switch { 'أ' or 'إ' or 'آ' or 'ٱ' => 'ا', 'ة' => 'ه', 'ى' => 'ي', 'ؤ' => 'و', 'ئ' => 'ي', _ => ch };
            if (char.IsLetterOrDigit(c)) { if (space && sb.Length > 0) sb.Append(' '); sb.Append(c); space = false; }
            else space = true;
        }
        return sb.ToString();
    }

    /// <summary>1 − Levenshtein distance ÷ longer length.</summary>
    public static double Similarity(string a, string b)
    {
        if (a.Length == 0 && b.Length == 0) return 1;
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (prev, cur) = (cur, prev);
        }
        return 1 - prev[b.Length] / (double)Math.Max(a.Length, b.Length);
    }
}
