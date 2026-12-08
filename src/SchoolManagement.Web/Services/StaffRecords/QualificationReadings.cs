using System.Text.RegularExpressions;

namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// The English reading of a qualification written in a staff workbook: the degree (<see cref="Title"/>), and the specialization,
/// university and grade only when the source itself names them. <see cref="Key"/> groups readings that mean the same
/// qualification (e.g. "ليسانس حقوق" and "Bachelor of Law" are both <c>LLB</c>), so two sources can be compared without
/// treating similar-looking but different degrees as one.
/// </summary>
public sealed record QualificationReading(string Key, string Title, string? Specialization = null, string? Institution = null, string? Grade = null)
{
    /// <summary>The degree level stated by the wording (never raised or lowered); "Not stated" when the source gives none.</summary>
    public string DegreeType => QualificationReadings.DegreeTypeOf(Key);
    /// <summary>True when the degree level or a needed field of study is missing from the wording.</summary>
    public bool IsIncomplete => DegreeType == QualificationReadings.NotStated || (QualificationReadings.NeedsField(Key) && Specialization is null);
}

/// <summary>
/// Egyptian qualification wording → professional English, for the exact values found in the staff workbooks. Only wording that
/// was checked is listed: nothing is guessed. A value that is not listed, or that is listed under <see cref="Unclear"/>, keeps
/// its original text and is flagged for review. The degree level is never raised or lowered (ليسانس / بكالوريوس = Bachelor;
/// دبلوم = Diploma; a value without a level stays without one), and a university is given only when the source names it.
/// </summary>
public static partial class QualificationReadings
{
    // Degrees (titles) used below.
    private const string Laws = "Bachelor of Laws (LL.B.)", Commerce = "Bachelor of Commerce", Science = "Bachelor of Science", Arts = "Bachelor of Arts",
        Education = "Bachelor of Education", ArtsEducation = "Bachelor of Arts and Education", ArtsEducationalSciences = "Bachelor of Arts and Educational Sciences",
        ScienceEducation = "Bachelor of Science and Education", MassCommunication = "Bachelor of Mass Communication",
        SpecificEducation = "Bachelor of Specific Education", PhysicalEducation = "Bachelor of Physical Education", Pharmacy = "Bachelor of Pharmacy",
        LanguagesTranslation = "Bachelor of Languages and Translation", EarlyChildhood = "Bachelor of Early Childhood Education",
        SecondaryCommerce = "Secondary Technical Diploma in Commerce";

    private const string AinShams = "Ain Shams University", AlAzhar = "Al-Azhar University", Alexandria = "Alexandria University",
        Helwan = "Helwan University", Benha = "Benha University";

    private static readonly Dictionary<string, QualificationReading> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        // ---- Staff List (1).xlsx, column D (Arabic) ----
        ["ليسانس حقوق"] = new("LLB", Laws),
        ["ليسانس حقوق - جامعة"] = new("LLB", Laws),                                              // "University" without its name: none given
        ["ليسانس حقوق - جامعة عين شمس مقبول"] = new("LLB", Laws, null, AinShams, "Pass"),
        ["بكالوريوس تجارة"] = new("BCOM", Commerce),
        ["بكالوريوس تجارة وادارة اعمال"] = new("BCOM", Commerce, "Business Administration"),
        ["بكالوريس علوم تخصص الكمياء والميكروبيولوجى - جامعة عين شمس"] = new("BSC", Science, "Chemistry and Microbiology", AinShams),
        ["بكالوريوس علوم علم حيوان جيد جدا جامعة الازهر"] = new("BSC", Science, "Zoology", AlAzhar, "Very Good"),
        ["بكالوريس علوم وتربية قسم فيزياء - جامعة عين شمس"] = new("BSCED", ScienceEducation, "Physics", AinShams),
        ["بكالوريوس تربية"] = new("BED", Education),
        ["بكالوريوس تربية لغة انجليزية"] = new("BED", Education, "English Language"),
        ["ليسانس اداب"] = new("BA", Arts),
        ["ليسانس اداب لغة انجليزية"] = new("BA", Arts, "English Language"),
        ["ليسانس اداب لغة عربية"] = new("BA", Arts, "Arabic Language"),
        ["ليسانس اداب تاريخ عام"] = new("BA", Arts, "General History"),
        ["ليسانس اداب لغات شرقية - فارسى - جامعة حلوان"] = new("BA", Arts, "Oriental Languages (Persian)", Helwan),
        ["ليسانس اداب وتربية"] = new("BAED", ArtsEducation),
        ["ليسانس فى الاداب والتربية - تخصص اللغة العربية و الدراسات الاسلامية جامعة عين شمس"] = new("BAED", ArtsEducation, "Arabic Language and Islamic Studies", AinShams),
        ["ليسانس فى الاداب والتربية شعبة اللغة العربية و الدراسات الاسلامية تعليم اساسى جامعة بنها"] = new("BAED", ArtsEducation, "Arabic Language and Islamic Studies (Basic Education)", Benha),
        ["ليسانس اداب وعلوم تربوية"] = new("BAEDSCI", ArtsEducationalSciences),
        ["ليسانس دراسات اسلامية لغة عربية"] = new("ISL", "Bachelor of Islamic Studies", "Arabic Language"),
        ["بكالوريس اعلام - اذاعة"] = new("BMC", MassCommunication, "Broadcasting"),                    // "اذاعة" as written: TV not added
        ["بكالوريوس اعلام"] = new("BMC", MassCommunication),
        ["بكالوريس تربية نوعية - قسم التربية الموسيقية - جامعة الاسكندرية"] = new("BSPED", SpecificEducation, "Music Education", Alexandria),
        ["بكالوريوس تربية رياضية"] = new("BPE", PhysicalEducation),
        ["بكالوريوس صسدلة"] = new("PHARM", Pharmacy),                                            // "صيدلة" with a typing slip
        ["ليسانس لغات وترجمة"] = new("LT", LanguagesTranslation),
        ["ليسانس لغات وترجمة لغة المانية"] = new("LT", LanguagesTranslation, "German"),
        ["بكالوريوس رياض اطفال"] = new("KG", EarlyChildhood, "Kindergarten"),
        ["تمريض"] = new("NURSING", "Nursing"),                                                   // level not stated: none added
        ["نظم ومعلومات"] = new("IS", "Information Systems"),                                     // level not stated
        ["دبلوم"] = new("DIP", "Diploma"),
        // دبلوم تجارة = the three-year commercial track of technical secondary education (Nuffic: "Secondary school technical
        // diploma in commerce"); it is not a post-secondary diploma, so "Diploma of Commerce" overstated it.
        ["دبلوم تجارة"] = new("DIPCOM", SecondaryCommerce),

        // ---- hiring reports, "Educational qualification" (English as typed) ----
        ["Bachelor of Law"] = new("LLB", Laws),
        ["Bachelor of Commers"] = new("BCOM", Commerce),
        ["Bachelor of Education"] = new("BED", Education),
        ["Bachelor of Art"] = new("BA", Arts),
        ["Bachelor of Art In English"] = new("BA", Arts, "English Language"),
        ["Bachelor of Art In Arabic"] = new("BA", Arts, "Arabic Language"),
        ["Bachelor of Art In History"] = new("BA", Arts, "History"),
        ["Bachelor of Art In Turky"] = new("BA", Arts, "Turkish Language"),
        ["Bachelor of Art In Social"] = new("BA", Arts, "Social"),                                // "Social" as written: not expanded
        ["Bachelor of Art & Education"] = new("BAED", ArtsEducation),
        ["Bachelor of Art & Educational Sciences"] = new("BAEDSCI", ArtsEducationalSciences),
        ["Bachelor of Art In Islamic Studies - Arabic"] = new("ISL", Arts, "Islamic Studies (Arabic)"),
        ["Bachelor of Language and Translation"] = new("LT", LanguagesTranslation),
        ["Bachelor of Languages and translation"] = new("LT", LanguagesTranslation),
        ["Bachelor of Language and Translation - German"] = new("LT", LanguagesTranslation, "German"),
        ["Bachelor of Pharmacy"] = new("PHARM", Pharmacy),
        ["Bachelor of pharmist"] = new("PHARM", Pharmacy),
        ["Bachelor of kindergarten"] = new("KG", EarlyChildhood, "Kindergarten"),
        ["Bachelor's degree in physical Education"] = new("BPE", PhysicalEducation),
        ["BachelorDegree In Economic"] = new("ECON", "Bachelor of Economics"),
        ["Business Information& System"] = new("IS", "Business Information Systems"),
        ["Computer Science"] = new("CS", "Computer Science"),                                    // level not stated
        ["business management"] = new("BM", "Business Management"),                              // level not stated
        ["nursing"] = new("NURSING", "Nursing"),
        ["Diplom"] = new("DIP", "Diploma"),
        ["Diploma in Tourism and hotels"] = new("TOUR", "Diploma in Tourism and Hotels"),
        ["High School"] = new("HS", "Secondary school certificate"),                            // track (general / technical) not stated
    };

    public const string NotStated = "Not stated";

    /// <summary>The degree level of a reading key.</summary>
    public static string DegreeTypeOf(string key) => key switch
    {
        "LLB" or "BCOM" or "BSC" or "BSCED" or "BED" or "BA" or "BAED" or "BAEDSCI" or "ISL" or "BMC" or "BSPED" or "BPE" or "PHARM" or "LT" or "KG"
            or "ECON" => "Bachelor's degree",
        "DIPCOM" => "Secondary technical diploma",
        "HS" => "Secondary school certificate",
        "DIP" or "TOUR" => "Diploma",
        _ => NotStated, // Nursing, Information Systems, Computer Science, Business Management: the level is not written
    };

    /// <summary>Degrees whose title does not say what was studied (the subject / department is needed to be complete).</summary>
    public static bool NeedsField(string key) => key is "BA" or "BAED" or "BAEDSCI" or "BED" or "BSC" or "BSCED" or "LT" or "ISL" or "BSPED" or "DIP";

    /// <summary>
    /// Two readings that describe the same qualification at different levels of detail (e.g. "High School" and دبلوم تجارة:
    /// both secondary level, the Arabic names the commercial track). Any other pair of different keys is a conflict.
    /// </summary>
    public static bool Compatible(string a, string b) => a == b || (a, b) is ("DIPCOM", "HS") or ("HS", "DIPCOM");

    /// <summary>
    /// A faithful English rendering of wording listed under <see cref="Unclear"/>, offered only as a starting point in the
    /// qualification editor (a Super Admin decides). It keeps the uncertainty visible and is never applied by an import.
    /// </summary>
    public static (string Title, string DegreeType, string? Specialization, string? Institution)? Suggestion(string? text) => Normalize(text) switch
    {
        "بكالوريوس نظم" => ("Bachelor's degree (field written only as \"Systems\")", "Bachelor's degree", null, null),
        "تجارة ادارة اعمال" => ("Commerce — Business Administration (degree level not stated)", NotStated, "Business Administration", null),
        "معهد تجارى" => ("Commercial institute qualification (level not stated)", NotStated, null, null),
        "معهد عالى علوم ادارية" => ("Higher Institute of Administrative Sciences qualification (degree not stated)", "Higher institute qualification", "Administrative Sciences", null),
        "ليسانس اداب دبلوم تربوي" => ("Bachelor of Arts; Educational Diploma (two qualifications in one entry)", "Bachelor's degree", null, null),
        _ => null,
    };

    /// <summary>Wording whose meaning is not certain enough to translate: kept as written and flagged, with the reason.</summary>
    private static readonly Dictionary<string, string> Unclear = new(StringComparer.OrdinalIgnoreCase)
    {
        ["بكالوريوس نظم"] = "A bachelor's degree in \"نظم\" (systems): the field is not clear (information systems, management systems…).",
        ["تجارة ادارة اعمال"] = "Commerce / business administration, but the degree level (bachelor's, diploma…) is not written.",
        ["معهد تجارى"] = "A commercial institute is named, but not the qualification it awarded or its level.",
        ["معهد عالى علوم ادارية"] = "A higher institute of administrative sciences is named, but not the degree it awarded.",
        ["ليسانس اداب دبلوم تربوي"] = "Two qualifications in one cell (a Bachelor of Arts and an educational diploma): which ones to record needs a decision.",
    };

    /// <summary>The source text with its spacing tidied (the lookup key); the stored original is never changed.</summary>
    public static string Normalize(string? text) => Spaces().Replace((text ?? "").Trim(), " ");

    /// <summary>The checked English reading, or null when the wording is unclear or was never checked.</summary>
    public static QualificationReading? Read(string? text) => Known.GetValueOrDefault(Normalize(text));

    /// <summary>Why a value cannot be translated (null when it can).</summary>
    public static string? Doubt(string? text)
    {
        var key = Normalize(text);
        if (key.Length == 0) return "Empty.";
        if (Known.ContainsKey(key)) return null;
        return Unclear.GetValueOrDefault(key) ?? "This wording has not been checked: it is kept exactly as written.";
    }

    /// <summary>True when the text contains Arabic letters.</summary>
    public static bool IsArabic(string? text) => text is not null && ArabicLetters().IsMatch(text);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"[؀-ۿ]")]
    private static partial Regex ArabicLetters();
}
