using System.Globalization;
using System.Text;

TimeZoneInfo germanyTz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

// Task 10: Exam info
string examTitle = ReadNonEmptyTitle();
DateTime examStartGermany = ReadGermanyExamStart(germanyTz);
int durationMinutes = ReadDurationMinutes();

DateTimeOffset examStartGermanyOffset = CreateOffsetFromLocal(examStartGermany, germanyTz);
DateTimeOffset examStartUtc = examStartGermanyOffset.ToUniversalTime();
DateTimeOffset examEndUtc = examStartUtc.AddMinutes(durationMinutes);
DateTimeOffset examEndGermanyOffset = TimeZoneInfo.ConvertTime(examEndUtc, germanyTz);

DateTimeOffset loginOpensUtc = examStartUtc.AddMinutes(-30);
DateTimeOffset loginClosesUtc = examStartUtc.AddMinutes(15);

StringBuilder examInfo = new StringBuilder();
examInfo.AppendLine("Exam             : " + examTitle);
examInfo.AppendLine($"Germany          : {examStartGermanyOffset:yyyy-MM-dd HH:mm} to {examEndGermanyOffset:yyyy-MM-dd HH:mm}");
examInfo.AppendLine($"UTC              : {examStartUtc:yyyy-MM-dd HH:mm} to {examEndUtc:yyyy-MM-dd HH:mm}");
examInfo.AppendLine($"Login opens      : {loginOpensUtc:yyyy-MM-dd HH:mm} UTC");
examInfo.AppendLine($"Login closes     : {loginClosesUtc:yyyy-MM-dd HH:mm} UTC");
Console.WriteLine(examInfo.ToString());

// Task 11: Answer key
string answerKey = ReadAnswerKey();
int questionCount = answerKey.Length;

// Task 18 counters
StringBuilder candidatesList = new StringBuilder();
int totalCandidates = 0;
int acceptedCount = 0;
int rejectedCount = 0;
int passedCount = 0;
int failedCount = 0;
int invalidSubmissionCount = 0;

double scoreSum = 0;
int scoredCount = 0;
double highestScore = 0;
int certCounter = 0;

while (true)
{
    // Task 12: Candidate name & location
    string candidateName = ReadCandidateName();
    int locationChoice = ReadLocationChoice();
    string locationName = GetLocationName(locationChoice);
    string locationTzId = GetLocationTzId(locationChoice);
    TimeZoneInfo candidateTz = TimeZoneInfo.FindSystemTimeZoneById(locationTzId);

    DateTimeOffset localStart = TimeZoneInfo.ConvertTime(examStartUtc, candidateTz);
    DateTimeOffset localEnd = TimeZoneInfo.ConvertTime(examEndUtc, candidateTz);
    Console.WriteLine($"Local exam start: {localStart:yyyy-MM-dd HH:mm} {localStart:zzz}");
    Console.WriteLine($"Local exam end  : {localEnd:yyyy-MM-dd HH:mm} {localEnd:zzz}");

    // Task 13: Login check
    DateTime loginLocal = ReadLocalDateTime(candidateTz);
    DateTimeOffset loginOffset = CreateOffsetFromLocal(loginLocal, candidateTz);
    DateTimeOffset loginUtc = loginOffset.ToUniversalTime();

    totalCandidates++;

    if (loginUtc < loginOpensUtc)
    {
        Console.WriteLine("Rejected: too early");
        rejectedCount++;
        candidatesList.AppendLine($"{totalCandidates}. {candidateName} | {locationName} | Rejected: too early");
        if (!ReadYesNo("Process another candidate? (Y/N): ")) break;
        continue;
    }

    if (loginUtc > loginClosesUtc || loginUtc > examEndUtc)
    {
        Console.WriteLine("Rejected: too late");
        rejectedCount++;
        candidatesList.AppendLine($"{totalCandidates}. {candidateName} | {locationName} | Rejected: too late");
        if (!ReadYesNo("Process another candidate? (Y/N): ")) break;
        continue;
    }

    acceptedCount++;
    DateTimeOffset candidateStartUtc;

    if (loginUtc < examStartUtc)
    {
        int waitMinutes = (int)Math.Ceiling((examStartUtc - loginUtc).TotalMinutes);
        Console.WriteLine($"Accepted, wait {waitMinutes} minutes");
        candidateStartUtc = examStartUtc;
    }
    else if (loginUtc == examStartUtc)
    {
        Console.WriteLine("Accepted on time");
        candidateStartUtc = examStartUtc;
    }
    else
    {
        int lateMinutes = (int)Math.Ceiling((loginUtc - examStartUtc).TotalMinutes);
        Console.WriteLine($"Accepted late by {lateMinutes} minutes");
        candidateStartUtc = loginUtc;
    }

    int availableMinutes = (int)(examEndUtc - candidateStartUtc).TotalMinutes;
    Console.WriteLine($"Available exam time: {availableMinutes} minutes");

    // Task 14: Submission check
    DateTime submissionLocal = ReadLocalDateTime(candidateTz);
    DateTimeOffset submissionOffset = CreateOffsetFromLocal(submissionLocal, candidateTz);
    DateTimeOffset submissionUtc = submissionOffset.ToUniversalTime();

    if (submissionUtc < candidateStartUtc || submissionUtc > examEndUtc)
    {
        Console.WriteLine("Submission rejected: outside the allowed time. The candidate gets no result.");
        invalidSubmissionCount++;
        candidatesList.AppendLine($"{totalCandidates}. {candidateName} | {locationName} | Invalid submission");
        if (!ReadYesNo("Process another candidate? (Y/N): ")) break;
        continue;
    }

    string answers = ReadCandidateAnswers(questionCount);

    // Task 15: Marking
    StringBuilder marking = new StringBuilder(questionCount);
    int correct = 0;
    for (int i = 0; i < questionCount; i++)
    {
        char ans = answers[i];
        char key = answerKey[i];
        if (ans == '-')
        {
            marking.Append('-');
        }
        else if (ans == key)
        {
            marking.Append('+');
            correct++;
        }
        else
        {
            marking.Append('X');
        }
    }

    double score = (double)correct / questionCount * 100.0;
    string grade = GetGrade(score);
    int usedMinutes = (int)(submissionUtc - candidateStartUtc).TotalMinutes;

    scoreSum += score;
    scoredCount++;
    if (scoredCount == 1 || score > highestScore) highestScore = score;

    bool passed = score >= 60.0;
    if (passed) passedCount++;
    else failedCount++;

    // Task 16: Result report
    PrintExamResult(
        candidateName,
        examTitle,
        locationName,
        usedMinutes,
        answerKey,
        answers,
        marking.ToString(),
        correct,
        questionCount,
        score,
        grade);

    // Task 17: Certificate
    if (passed)
    {
        certCounter++;
        DateTimeOffset subGermany = TimeZoneInfo.ConvertTime(submissionUtc, germanyTz);
        string certDate = subGermany.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string expiryDate = subGermany.AddYears(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string initials = GetInitials(candidateName);
        string certNumber = $"CERT-{certDate.Replace("-", string.Empty)}-{initials}-{certCounter:D4}";

        StringBuilder cert = new StringBuilder();
        cert.AppendLine("Certificate {NUMBER}");
        cert.AppendLine("This certifies that {NAME} passed {EXAM}");
        cert.Append("with grade {GRADE} on {DATE}. Valid until {EXPIRY}.");
        cert.Replace("{NUMBER}", certNumber);
        cert.Replace("{NAME}", candidateName);
        cert.Replace("{EXAM}", examTitle);
        cert.Replace("{GRADE}", grade);
        cert.Replace("{DATE}", certDate);
        cert.Replace("{EXPIRY}", expiryDate);

        Console.WriteLine();
        Console.WriteLine(cert.ToString());
    }

    candidatesList.AppendLine($"{totalCandidates}. {candidateName} | {locationName} | {grade} {score:F2}%");

    if (!ReadYesNo("Process another candidate? (Y/N): "))
        break;
}

// Task 18: End of day summary
candidatesList.Insert(0, $"CANDIDATES TODAY: {totalCandidates}{Environment.NewLine}");
Console.WriteLine();
Console.Write(candidatesList.ToString());
Console.WriteLine($"Accepted          : {acceptedCount}");
Console.WriteLine($"Rejected          : {rejectedCount}");
Console.WriteLine($"Passed            : {passedCount}");
Console.WriteLine($"Failed            : {failedCount}");
Console.WriteLine($"Invalid submission: {invalidSubmissionCount}");

if (scoredCount == 0)
{
    Console.WriteLine("Average score     : N/A");
    Console.WriteLine("Highest score     : N/A");
}
else
{
    Console.WriteLine($"Average score     : {scoreSum / scoredCount:F2}%");
    Console.WriteLine($"Highest score     : {highestScore:F2}%");
}

static string ReadTrimmed(string prompt)
{
    Console.Write(prompt);
    return (Console.ReadLine() ?? string.Empty).Trim();
}

static string ReadNonEmptyTitle()
{
    while (true)
    {
        string title = ReadTrimmed("Exam title: ");
        if (!string.IsNullOrEmpty(title)) return title;
        Console.WriteLine("Title cannot be empty.");
    }
}

static DateTime ReadGermanyExamStart(TimeZoneInfo tz)
{
    while (true)
    {
        string dStr = ReadTrimmed("Exam date in Germany (yyyy-MM-dd): ");
        string tStr = ReadTrimmed("Exam time in Germany (HH:mm): ");

        if (!DateOnly.TryParseExact(dStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly d) ||
            !TimeOnly.TryParseExact(tStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly t))
        {
            Console.WriteLine("Invalid date or time.");
            continue;
        }

        DateTime dt = d.ToDateTime(t);
        if (tz.IsInvalidTime(dt))
        {
            Console.WriteLine("This time does not exist. Enter another time.");
            continue;
        }
        if (tz.IsAmbiguousTime(dt))
        {
            Console.WriteLine("This time happens twice. Enter another time.");
            continue;
        }
        return dt;
    }
}

static int ReadDurationMinutes()
{
    while (true)
    {
        string s = ReadTrimmed("Duration in minutes (1-480): ");
        if (int.TryParse(s, out int val) && val >= 1 && val <= 480)
            return val;
        Console.WriteLine("Invalid duration.");
    }
}

static string ReadAnswerKey()
{
    while (true)
    {
        string raw = ReadTrimmed("Answer key: ").ToUpperInvariant();
        StringBuilder sb = new StringBuilder(raw.Length);
        bool valid = true;

        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == ' ') continue;
            if (c is 'A' or 'B' or 'C' or 'D')
                sb.Append(c);
            else
            {
                valid = false;
                break;
            }
        }

        if (valid && sb.Length > 0) return sb.ToString();
        Console.WriteLine("Invalid answer key. Use the letters A to D only.");
    }
}

static string ReadCandidateName()
{
    while (true)
    {
        string input = ReadTrimmed("Candidate full name: ");
        if (string.IsNullOrWhiteSpace(input))
        {
            Console.WriteLine("Invalid name. Enter first and last name, letters only.");
            continue;
        }

        bool valid = true;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (!char.IsLetter(c) && c != ' ')
            {
                valid = false;
                break;
            }
        }

        if (!valid)
        {
            Console.WriteLine("Invalid name. Enter first and last name, letters only.");
            continue;
        }

        StringBuilder sb = new StringBuilder(input.Length);
        bool newWord = true;
        int words = 0;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == ' ')
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != ' ')
                {
                    sb.Append(' ');
                    newWord = true;
                }
            }
            else
            {
                if (newWord) words++;
                sb.Append(newWord ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
                newWord = false;
            }
        }

        string cleaned = sb.ToString().Trim();
        if (words < 2 || cleaned.Length == 0)
        {
            Console.WriteLine("Invalid name. Enter first and last name, letters only.");
            continue;
        }
        return cleaned;
    }
}

static int ReadLocationChoice()
{
    while (true)
    {
        string s = ReadTrimmed("Location (1 Germany, 2 Egypt, 3 UAE, 4 New York): ");
        if (s is "1" or "2" or "3" or "4") return int.Parse(s, CultureInfo.InvariantCulture);
        Console.WriteLine("Invalid location. Enter a number from 1 to 4.");
    }
}

static string GetLocationName(int choice) => choice switch
{
    1 => "Germany",
    2 => "Egypt",
    3 => "UAE",
    4 => "New York",
    _ => "Germany"
};

static string GetLocationTzId(int choice) => choice switch
{
    1 => "Europe/Berlin",
    2 => "Africa/Cairo",
    3 => "Asia/Dubai",
    4 => "America/New_York",
    _ => "Europe/Berlin"
};

static DateTime ReadLocalDateTime(TimeZoneInfo tz)
{
    while (true)
    {
        string s = ReadTrimmed("Local time (yyyy-MM-dd HH:mm): ");
        if (!DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
        {
            Console.WriteLine("Invalid date or time.");
            continue;
        }
        if (tz.IsInvalidTime(dt))
        {
            Console.WriteLine("This time does not exist. Enter another time.");
            continue;
        }
        if (tz.IsAmbiguousTime(dt))
        {
            Console.WriteLine("This time happens twice. Enter another time.");
            continue;
        }
        return dt;
    }
}

static DateTimeOffset CreateOffsetFromLocal(DateTime local, TimeZoneInfo tz)
{
    TimeSpan offset = tz.IsAmbiguousTime(local)
        ? tz.GetAmbiguousTimeOffsets(local)[0]
        : tz.GetUtcOffset(local);
    return new DateTimeOffset(local, offset);
}

static string ReadCandidateAnswers(int expectedLength)
{
    while (true)
    {
        string raw = ReadTrimmed("Answers (A-D, - for blank): ").ToUpperInvariant();
        StringBuilder sb = new StringBuilder(raw.Length);
        bool valid = true;

        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == ' ') continue;
            if (c is 'A' or 'B' or 'C' or 'D' or '-')
                sb.Append(c);
            else
            {
                valid = false;
                break;
            }
        }

        if (!valid || sb.Length != expectedLength)
        {
            Console.WriteLine("Invalid answers. Use A to D, or - for a blank.");
            continue;
        }
        return sb.ToString();
    }
}

static string GetGrade(double score) => score switch
{
    >= 90 => "Excellent",
    >= 80 => "Very Good",
    >= 70 => "Good",
    >= 60 => "Pass",
    _ => "Fail"
};

static string GetInitials(string fullName)
{
    int spaceIdx = fullName.IndexOf(' ');
    char first = fullName[0];
    char last = spaceIdx >= 0 && spaceIdx + 1 < fullName.Length ? fullName[spaceIdx + 1] : first;
    return $"{char.ToUpperInvariant(first)}{char.ToUpperInvariant(last)}";
}

static bool ReadYesNo(string prompt)
{
    while (true)
    {
        string s = ReadTrimmed(prompt).ToUpperInvariant();
        if (s == "Y") return true;
        if (s == "N") return false;
        Console.WriteLine("Enter Y or N.");
    }
}

static void PrintExamResult(
    string candidate,
    string exam,
    string location,
    int usedMinutes,
    string key,
    string answers,
    string marking,
    int correct,
    int total,
    double score,
    string grade)
{
    StringBuilder sb = new StringBuilder();
    sb.AppendLine("EXAM RESULT");
    AppendAligned(sb, "Candidate", candidate);
    AppendAligned(sb, "Exam", exam);
    AppendAligned(sb, "Location", location);
    AppendAligned(sb, "Used time", $"{usedMinutes} minutes");
    AppendAligned(sb, "Answer key", key);
    AppendAligned(sb, "Your answers", answers);
    AppendAligned(sb, "Marking", marking);
    AppendAligned(sb, "Correct", $"{correct} of {total}");
    AppendAligned(sb, "Score", $"{score:F2}%");
    AppendAligned(sb, "Grade", grade);
    Console.WriteLine(sb.ToString());
}

static void AppendAligned(StringBuilder sb, string label, string value)
{
    const int labelWidth = 13;
    sb.Append(label.PadRight(labelWidth)).Append(": ").AppendLine(value);
}