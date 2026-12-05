namespace SchoolManagement.Web.Services;

/// <summary>
/// Discipline Policy (read-only reference, /discipline-policy): the English text of the Ministry's Regulation on Educational
/// Motivation and School Discipline (Ministerial Decree No. 150 of 4 September 2024), translated from the pages the school
/// provided as nine photographs in "E:\noo\Discipline policy" (decree pages 9–12, a partial page between 12 and 15, and
/// pages 15–18: Articles 12–16 and 19–21). Nothing is stored in the database.
///
/// Every provision of those pages is here, with the decree's own numbers (1.1, 2.3, 13 …). Short lead-ins ("Documentation",
/// "First-degree violations" …), the theme headings that group the principal's duties, and the authority columns of the
/// penalty table are reading aids taken from the text itself (the columns restate Article 15); they add no rule.
/// <see cref="Article.Sources"/> maps each article to its photographs for verification only: it is never shown on the page.
/// Handwritten marks on the photocopies (circles, underlines, margin notes) are not part of the regulation.
/// </summary>
public static class DisciplinePolicy
{
    public const string RegulationTitle = "Regulation on Educational Motivation and School Discipline in Pre-University Education";

    /// <summary>One provision. <see cref="Code"/> is the decree's own number; <see cref="Lead"/> a short bold lead-in; <see cref="Sub"/> its conditions or consequences.</summary>
    public sealed record Item(string Text, string? Code = null, string? Lead = null, IReadOnlyList<string>? Sub = null);

    /// <summary>How a list is set: plain bullets, the decree's codes (1.1 …) in a column, or numbered provisions separated by rules.</summary>
    public enum ListStyle { Bullets, Codes, Provisions, Ladder }

    /// <summary>A run of provisions, optionally under a theme heading.</summary>
    public sealed record Group(IReadOnlyList<Item> Items, ListStyle Style, string? Heading = null);

    /// <summary>
    /// Who may impose the graduated penalties (Article 15, provisions 1, 3 and 4): penalties 1 to <see cref="UpTo"/>, for the
    /// <see cref="Violations"/>. Shown as the authority columns of the penalty table; it restates Article 15 and adds nothing.
    /// </summary>
    public sealed record Authority(string Name, string Short, string Violations, int UpTo);

    public static readonly IReadOnlyList<Authority> PenaltyAuthorities =
    [
        new("Teacher or activity supervisor", "Teacher", "First-degree violations", 5),
        new("School principal", "Principal", "Second-degree violations", 8),
        new("School Protection Committee", "Committee", "Third-degree violations", 13),
    ];

    /// <summary>One photographed page of the decree, for verification (never shown).</summary>
    public sealed record Source(string File, string Page);

    /// <summary>
    /// One article or decision. <see cref="Level"/> (1–4) marks the four degrees of violation; <see cref="Descriptor"/> is the degree's gravity.
    /// </summary>
    public sealed record Article(string Id, string Label, string Title, string? Intro, IReadOnlyList<Group> Groups, IReadOnlyList<Source> Sources,
        int? Level = null, string? Descriptor = null)
    {
        public IEnumerable<Item> Items => Groups.SelectMany(g => g.Items);
    }

    /// <summary>
    /// A policy area: <see cref="Description"/> is the one-line summary in its header (page wording, not regulation text);
    /// <see cref="Intro"/> is regulation text that opens the section (Article 12's lead), shown under the header.
    /// </summary>
    public sealed record Section(string Id, string Number, string Title, string Articles, string Description, string? Intro, IReadOnlyList<Article> Content);

    // The nine photographs (verification only).
    public static readonly Source Page9 = new("WhatsApp Image 2026-12-03 at 1.52.13 PM.jpeg", "9");
    public static readonly Source Page10 = new("WhatsApp Image 2026-12-03 at 1.52.26 PM.jpeg", "10");
    public static readonly Source Page11 = new("WhatsApp Image 2026-12-03 at 1.52.46 PM.jpeg", "11");
    public static readonly Source Page12 = new("WhatsApp Image 2026-12-03 at 1.53.27 PM.jpeg", "12");
    public static readonly Source PagePartial = new("WhatsApp Image 2026-12-03 at 1.54.23 PM.jpeg", "partial (number not visible)");
    public static readonly Source Page15 = new("WhatsApp Image 2026-12-03 at 1.54.49 PM.jpeg", "15");
    public static readonly Source Page16 = new("WhatsApp Image 2026-12-03 at 1.55.06 PM.jpeg", "16");
    public static readonly Source Page17 = new("WhatsApp Image 2026-12-03 at 1.55.45 PM.jpeg", "17");
    public static readonly Source Page18 = new("WhatsApp Image 2026-12-03 at 1.55.29 PM.jpeg", "18");
    public static readonly IReadOnlyList<Source> AllSources = [Page9, Page10, Page11, Page12, PagePartial, Page15, Page16, Page17, Page18];

    private static Item C(string code, string text) => new(text, code);
    private static Item N(string code, string lead, string text, params string[] sub) => new(text, code, lead, sub.Length == 0 ? null : sub);
    private static Item B(string text, params string[] sub) => new(text, Sub: sub.Length == 0 ? null : sub);
    private static Item L(string lead, string text) => new(text, Lead: lead);
    private const string Repeated = "On repetition, the higher penalty applies.";

    public static readonly IReadOnlyList<Section> Sections =
    [
        new("violations", "01", "Behavioural Violations", "Article 12",
            "The four degrees of behavioural violation, from minor to very serious.",
            "Behavioural violations fall into four degrees according to their gravity and severity and their effect on the student, the " +
            "learning environment and society at large. Each degree is handled under the procedures of this Regulation. Every violation " +
            "must be documented using the approved systems and forms, and addressed in accordance with educational values and regulations.",
        [
            new("first-degree", "Article 12 · First", "First-Degree Violations", null,
            [
                new([
                    C("1.1", "Late arrival at, or non-participation in, the morning assembly without an acceptable excuse."),
                    C("1.2", "Late arrival for the start of a lesson without an acceptable excuse."),
                    C("1.3", "Failure to wear the school uniform or the school sports uniform without an acceptable excuse."),
                    C("1.4", "Long hair for boys, or unconventional haircuts for boys or girls."),
                    C("1.5", "Failure to bring textbooks and school supplies without an acceptable excuse."),
                    C("1.6", "Failure to follow the rules of positive conduct inside and outside the classroom — for example, not remaining calm " +
                             "and orderly during lessons, or making inappropriate noises inside or outside the classroom."),
                    C("1.7", "Sleeping during lessons or official school activities without justification, once the student’s health has been checked."),
                    C("1.8", "Eating during lessons or the morning assembly without justification or permission, once the student’s health has been checked."),
                    C("1.9", "Failure to submit homework and assigned tasks on time."),
                    C("1.10", "Misuse of electronic devices, such as tablets, during lessons — including playing electronic games and wearing headphones in class."),
                    C("1.11", "Any similar violation, as determined by the School Protection Committee."),
                ], ListStyle.Codes),
            ], [Page9], Level: 1, Descriptor: "Minor"),
            new("second-degree", "Article 12 · Second", "Second-Degree Violations", null,
            [
                new([
                    C("2.1", "Absence from school without an acceptable excuse at any time, including before and after holidays, breaks and " +
                             "weekends, and before examinations."),
                    C("2.2", "Entering or leaving the classroom during a lesson without permission."),
                    C("2.3", "Non-attendance at school activities and events without an acceptable excuse."),
                    C("2.4", "Inciting fights, or threatening or intimidating any fellow student at school."),
                    C("2.5", "Any conduct contrary to public decency, to school order, or to the values and customs of society — for example, " +
                             "imitating the opposite sex in dress and appearance, such as haircuts, or wearing make-up."),
                    C("2.6", "Writing on school furniture or on school-bus seats, or playing with the alarm bell or the lift."),
                    C("2.7", "Bringing a mobile phone, or misusing any means of communication."),
                    C("2.8", "Any similar violation, as determined by the School Protection Committee."),
                ], ListStyle.Codes),
            ], [Page10], Level: 2, Descriptor: "Moderately serious"),
            new("third-degree", "Article 12 · Third", "Third-Degree Violations", null,
            [
                new([
                    C("3.1", "Bullying of any type or form."),
                    C("3.2", "Cheating, or attempting to cheat."),
                    C("3.3", "Copying homework, reports, research papers or projects and presenting them as one’s own work."),
                    C("3.4", "Verbal abuse of, or insolence towards, students, staff or visitors to the school."),
                    C("3.5", "Smoking on school premises, or possessing smoking materials."),
                    C("3.6", "Refusing to comply with search instructions, or to surrender prohibited items."),
                    C("3.7", "Leaving school without permission, or running away during the school day."),
                    C("3.8", "Attempting to defame fellow students or school staff on social media, and abusing them."),
                    C("3.9", "Impersonating another person in school dealings, or forging school documents."),
                    C("3.10", "Damaging or vandalising school furniture, equipment or facilities, or misappropriating them."),
                    C("3.11", "Tampering with, vandalising or damaging school buses, or harming the driver, the bus supervisor or road users."),
                    C("3.12", "Physical assault on others at school that causes no injury to the person assaulted."),
                    C("3.13", "Failure to follow safety and security instructions."),
                    C("3.14", "Photographing school staff or students, or possessing, publishing or circulating their photographs, without their permission."),
                    C("3.15", "Any similar violation, as determined by the School Protection Committee."),
                ], ListStyle.Codes),
            ], [Page10], Level: 3, Descriptor: "Serious"),
            new("fourth-degree", "Article 12 · Fourth", "Fourth-Degree Violations",
                "Acts that constitute criminal offences punishable by law.",
                [], [Page11], Level: 4, Descriptor: "Very serious"),
        ]),

        new("penalties", "02", "Disciplinary Penalties and Procedures", "Articles 13–15",
            "The graduated penalties, how they are applied, and who may impose each of them.", null,
        [
            new("graduated-penalties", "Article 13", "Graduated Penalties",
                "When a student commits any of the violations set out in the preceding articles, the following penalties apply in graduated order:",
            [
                new([
                    C("1", "Verbal warning."),
                    C("2", "Written warning."),
                    C("3", "Additional school tasks, carried out after the end of the school day."),
                    C("4", "Other additional school tasks and duties, carried out after the end of the school day."),
                    C("5", "Deduction of some or all of the student’s behaviour marks in one or more subjects."),
                    C("6", "Referral to the social worker."),
                    C("7", "Summoning the parent or guardian."),
                    C("8", "Temporary suspension from school for one week."),
                    C("9", "Temporary suspension from school for two weeks."),
                    C("10", "Temporary suspension from school until the end of the semester."),
                    C("11", "Temporary suspension from school for a full academic year."),
                    C("12", "Disciplinary transfer to another school."),
                    C("13", "Transfer to the external (non-attending) study system."),
                ], ListStyle.Ladder),
            ], [Page11]),
            new("penalty-procedures", "Article 14", "Procedures for Applying Penalties", null,
            [
                new([
                    L("Documentation", "In every case, whoever imposes a penalty documents the violation and the penalty decision, submits them to the " +
                                       "School Protection Committee and informs the parent or guardian. The records are kept in the student’s file."),
                    L("Material damage", "Where a violation has caused material damage, the parent or guardian must pay the cost of repairing or " +
                                         "replacing whatever was damaged."),
                    L("Fourth-degree violations", "The school principal must notify the competent authorities and suspend the student from study " +
                                                  "until those authorities have completed their investigation and issued a decision on the violation."),
                ], ListStyle.Bullets),
            ], [Page11]),
            new("penalty-scope", "Article 15", "Scope of Penalties: Who Imposes Them", null,
            [
                new([
                    N("1", "First-degree violations", "Penalties 1 to 5 apply in graduated order. They are imposed by the teacher, or by the " +
                        "supervisor of the school activity during which the violation occurred.", Repeated),
                    N("2", "Reporting more serious violations", "If a student commits a second-, third- or fourth-degree violation, the teacher or the " +
                        "supervisor of the school activity during which it occurred reports the violation to the school principal, who takes the appropriate action."),
                    N("3", "Second-degree violations", "Penalties 1 to 8 apply in graduated order. They are imposed by the school principal.", Repeated),
                    N("4", "Third-degree violations", "Penalties 1 to 13 apply in graduated order. They are imposed by the School Protection Committee.",
                        Repeated,
                        "If the Committee decides on either of the last two penalties, (12) or (13), the matter is referred to the Protection " +
                        "Committee of the Educational Administration, which takes the measures needed to carry out the decision."),
                    N("5", "Parents or guardians who do not cooperate", "If a parent or guardian, when summoned, refuses to attend or to send a " +
                        "representative, or refuses to cooperate with the school over the student’s behavioural violations:",
                        "the matter is referred to the Legal Affairs Department for the necessary action; and",
                        "the parent or guardian is notified by official letter, or by text message through the Ministry’s official messaging system."),
                    N("6", "Behaviour that cannot be corrected", "If, according to the school psychologist’s assessment and recommendation at the end " +
                        "of the academic year, the student’s behaviour cannot be corrected:",
                        "the Director of the competent Directorate of Education issues a decision suspending the student’s enrolment in schools " +
                        "and barring them entirely from attending, with transfer to the home-study or workers’ education system, as appropriate; and",
                        "once all means of remediation have been exhausted, a decision is taken to expel the student permanently from regular " +
                        "education to the vocational rehabilitation system or the workers’ system."),
                ], ListStyle.Provisions),
            ], [Page12]),
        ]),

        new("parents", "03", "Duties of Parents and Guardians", "Article 16",
            "What the regulation requires of every parent and guardian.", null,
        [
            new("parent-duties", "Article 16", "Duties of Parents and Guardians", null,
            [
                new([
                    C("1", "Comply with the rules and educational instructions set by the school."),
                    C("2", "Comply with the legal and disciplinary rules established by the school, so that the educational process runs smoothly."),
                    C("3", "Refrain from accosting any member of the teaching staff or their assistants, whether by word, deed or gesture."),
                    C("4", "Refrain from interfering, directly or indirectly, in the educational process."),
                ], ListStyle.Codes),
            ], [Page12]),
        ]),

        new("principles", "04", "Principles for Applying Disciplinary Measures", "Article 19",
            "Rights, duties and responsibilities under the Regulation on Educational Motivation and School Discipline.", null,
        [
            new("measure-principles", "Article 19", "Requirements for Every Disciplinary Measure",
                "Whenever a disciplinary measure is used to address a violation by a student, the following must be observed:",
            [
                new([
                    C("1", "The penalty is proportionate in type, degree and timing to the type of violation committed, its seriousness and when it occurred."),
                    C("2", "The student’s circumstances are understood — age, educational level, gender, and social and economic situation — with " +
                           "due regard to their physical, psychological and mental health."),
                    C("3", "Both the student and their parent or guardian understand the penalty for the violation committed."),
                    C("4", "The School Protection Committee keeps its proceedings confidential when it meets."),
                    C("5", "The penalty chosen is the one most useful and effective in improving the student’s behaviour."),
                    C("6", "Members of the School Protection Committee coordinate and cooperate with the social worker in studying students’ problems."),
                    C("7", "Emphasis is placed on group interventions with students, to strengthen the social fabric of the school."),
                    C("8", "Behavioural violations not covered by the educational interventions and remedial procedures in this Regulation are " +
                           "classified by the social worker according to their scale and seriousness, and presented to the School Protection Committee."),
                    C("9", "Measures issued by the Protection Committee are applied firmly once they are adopted."),
                    C("10", "A variety of behaviour-modification methods is used, suited to what the student will accept."),
                    C("11", "Harshness, psychological harm, hurtful remarks, insults, mockery and personal humiliation are avoided."),
                    C("12", "Measures are not applied to a whole class or school for a mistake made by one student."),
                    C("13", "Measures are applied at the right time, according to the type and degree of the behaviour."),
                    C("14", "All students at the school are treated with justice and equality."),
                    C("15", "Measures suit the student’s stage of development and special needs and the nature of the behaviour, taking into " +
                            "account how often the violations recur and their degree."),
                    C("16", "The exact type of negative behaviour is identified before any corrective measure begins."),
                    C("17", "Care is taken not to impose any penalty without considering whether the school has fulfilled its preventive " +
                            "responsibilities and documented them."),
                    C("18", "The student’s confidentiality and privacy are protected, and the student is never publicly shamed."),
                ], ListStyle.Codes),
            ], [PagePartial, Page15]),
        ]),

        new("responsibilities", "05", "Responsibilities of the School", "Articles 20–21",
            "The school’s values, and the roles of the principal, the social worker and psychologist, and teachers.", null,
        [
            new("school-values", "Article 20", "A Learning Environment That Supports Discipline",
                "To achieve the objectives of this Regulation, every school must provide an educational and cultural environment that encourages " +
                "learning and promotes discipline, built on the following values:",
            [
                new([
                    C("1", "Commitment to, and responsibility for, the school’s mission and objectives."),
                    C("2", "Adherence by all school staff to ethical values, and work to instil positive behaviour that sets an example for everyone."),
                    C("3", "Attention to students’ needs: improving their performance, helping them solve their problems, involving them in " +
                           "decision-making, and supporting their activities inside and outside the classroom."),
                    C("4", "Promotion of cooperation, a commitment to improvement, and hard work throughout the school."),
                    C("5", "A culture of dialogue and tolerance among students and teachers, with opportunities for training and for acquiring the necessary skills."),
                    C("6", "Alternative approaches to managing behaviour, applied with respect for everyone."),
                    C("7", "A shared spirit of participation, commitment and responsibility in the school community for confronting any negative behaviour that may arise."),
                    C("8", "Encouraging students to take part in extracurricular activities, making time for these activities after the school day, " +
                           "and encouraging families and community institutions to join these gatherings."),
                    C("9", "Keeping the school clean and attractive through painting, purposeful murals and the rehabilitation of the school garden."),
                    C("10", "Regular supervision to reduce friction between students and limit injuries."),
                    C("11", "Safety and security measures in hazardous corridors, at gates and on perimeter walls."),
                    C("12", "Supervision of students during activity lessons, especially physical education, to reduce sports injuries."),
                ], ListStyle.Codes),
            ], [Page15, Page16]),
            new("administration", "Article 21", "Roles of the School Administration",
                "The roles and responsibilities of the school administration are divided as follows:",
                [], [Page16]),
            new("principal", "Article 21 · 1", "The School Principal",
                "The principal plays an essential role in strengthening school discipline and reducing problems, by:",
            [
                new([
                    B("Setting an example in educational practice and in managing the behaviour of students and teachers."),
                    B("Motivating teachers to use educational approaches to managing student behaviour."),
                    B("Supporting the social worker in delivering events and activities, and affirming the importance of their role."),
                    B("Supporting teachers and providing purposeful activities for them."),
                    B("Monitoring how teachers deal with students, through continuous follow-up during the school day."),
                    B("Treating teachers fairly, without discrimination in rights or duties."),
                    B("Raising teachers’ awareness of positive discipline methods in the classroom, instead of physical or psychological punishment."),
                ], ListStyle.Bullets, Heading: "Leadership and staff"),
                new([
                    B("Promoting student activities and providing the resources needed to run them."),
                    B("Establishing effective communication with students to identify their needs, their problems and the difficulties that hinder their learning."),
                    B("Supervising students’ arrival at and departure from school, and monitoring their behaviour in the school corridors."),
                    B("Activating the suggestions box."),
                    B("Running programmes that help students and teachers solve school problems."),
                ], ListStyle.Bullets, Heading: "Students"),
                new([
                    B("Maintaining constant communication with parents and guardians, and holding regular meetings with them."),
                    B("Informing parents and guardians of school policies in plain language, and notifying them immediately of any change."),
                    B("Allowing parents and guardians into the school to follow their children’s progress at times set by the school administration, " +
                      "provided that meetings take place in the designated areas.",
                      "Parents and guardians may not walk around inside classrooms, except for specific reasons and by prior arrangement."),
                    B("Notifying the parent or guardian as soon as possible if the student suffers any harm while at school."),
                    B("Informing the parent or guardian, in a written report, of any measures imposed on the student under the Regulation and the " +
                      "reasons for them, stating their right to appeal against the penalty."),
                ], ListStyle.Bullets, Heading: "Parents and guardians"),
                new([
                    B("Applying the Regulation on Educational Motivation and School Discipline, including the rights and duties it sets out, and " +
                      "keeping a register of common violations and of the preventive and remedial approaches to them."),
                    B("Approving the discipline records of students who commit violations and the required periodic reports, and submitting them " +
                      "to the Educational Administration."),
                    B("Taking the necessary measures to exclude anyone from outside the education system who causes disturbances, obstructs work, " +
                      "or attacks the property of others, school buildings or people attending the school, for purposes inconsistent with the " +
                      "school’s normal function."),
                    B("In the secondary stage: applying the electronic absence-recording system in every secondary grade."),
                ], ListStyle.Bullets, Heading: "Regulation, records and security"),
            ], [Page16, Page17]),
            new("specialist", "Article 21 · 2", "The Social Worker and the School Psychologist", null,
            [
                new([
                    B("Preparing the plan and timetable for promoting positive behaviour and reducing negative behaviour."),
                    B("Raising students’ awareness of their duties and rights."),
                    B("Receiving the cases of students who commit violations, studying them and preparing an intervention plan."),
                    B("Receiving complaints of physical or psychological abuse, or of any violation of a student’s rights, within the school, and " +
                      "taking the necessary action under the applicable laws and procedures."),
                    B("Reviewing and assessing how students behave towards one another on the way to and from school, on school buses, at school, " +
                      "and during school activities inside and outside the school."),
                    B("Compiling statistics on violations at each level, and setting remedial policies where violations recur."),
                    B("Keeping the discipline records of students who commit violations, in strict confidence."),
                    B("Identifying and following up students at risk, and preparing the necessary treatment plan."),
                    B("Handling psychological and behavioural cases, and running remedial programmes to modify student behaviour."),
                    B("Ensuring that tasks and responsibilities are distributed according to the different roles and within the required framework of work."),
                ], ListStyle.Bullets),
            ], [Page18]),
            new("teachers", "Article 21 · 3", "Teachers: Responsibilities and Powers",
                "The teacher is a role model for students — in conduct, ethics, professional excellence, dealings with others and attention to " +
                "student discipline — by:",
            [
                new([
                    B("Understanding the characteristics of each stage of development, students’ needs, the factors that influence their behaviour, and the appropriate way to modify it."),
                    B("Avoiding outbursts of temper and the use of violence as a means of controlling behaviour."),
                    B("Taking an active part in purposeful educational programmes that promote school discipline."),
                    B("Treating students with fairness and equality."),
                    B("Involving students in decisions related to the educational process."),
                    B("Encouraging students to take part in school committees and in a range of activities."),
                    B("Working with the social worker on behavioural issues that require professional intervention."),
                    B("Maintaining order and discipline among students attending or taking part in activities sponsored or approved by the " +
                      "Directorate, whether inside or outside the school."),
                    B("Treating students courteously and respectfully, preserving their dignity, without discrimination between students."),
                    B("Not ignoring wrong or repeated behaviour by a student in class."),
                    B("Reporting students’ unacceptable behaviour to the school principal."),
                ], ListStyle.Bullets),
            ], [Page18]),
        ]),
    ];

    /// <summary>Every article of every section, in page order.</summary>
    public static IEnumerable<Article> AllArticles => Sections.SelectMany(s => s.Content);

    /// <summary>The four degrees of violation (Article 12), </summary>
    public static IEnumerable<Article> Degrees => AllArticles.Where(a => a.Level is not null);
}
