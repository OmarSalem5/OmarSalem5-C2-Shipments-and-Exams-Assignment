using System.Globalization;
using System.Text;

const string CurrentUtcString = "2026-12-24 15:00";
DateTimeOffset currentUtc = DateTimeOffset.ParseExact(
    CurrentUtcString,
    "yyyy-MM-dd HH:mm",
    CultureInfo.InvariantCulture,
    DateTimeStyles.AssumeUniversal);

StringBuilder dailySummary = new StringBuilder();
int totalShipments = 0;
int countScheduled = 0;
int countInTransit = 0;
int countOverdue = 0;
int countOnTime = 0;
int countLate = 0;

TimeSpan totalTripTime = TimeSpan.Zero;
int deliveredCount = 0;

while (true)
{
    // Task 01: Shipment reference
    string reference = ReadReference();

    // Task 02: Customer name
    string customerName = ReadCustomerName();

    // Task 03: Origin, Destination, Category
    string origin = ReadCenter("Origin: ");
    string destination = ReadDestination(origin);
    string category = ReadCategory();

    // Task 04: Registration date & time (local to origin)
    string originTzId = GetCenterTimeZoneId(origin);
    TimeZoneInfo originTz = TimeZoneInfo.FindSystemTimeZoneById(originTzId);
    DateTime registeredLocal = ReadLocalDateTime(
        "Registration date (yyyy-MM-dd): ",
        "Registration time (HH:mm): ",
        originTz);

    DateTimeOffset registeredOffset = CreateOffsetFromLocal(registeredLocal, originTz);
    DateTimeOffset registeredUtc = registeredOffset.ToUniversalTime();

    // Task 05: Dispatch calculation
    DateTime dispatchLocal = CalculateDispatchLocal(registeredLocal, origin, originTz);
    DateTimeOffset dispatchOffset = CreateOffsetFromLocal(dispatchLocal, originTz);
    DateTimeOffset dispatchUtc = dispatchOffset.ToUniversalTime();

    string destTzId = GetCenterTimeZoneId(destination);
    TimeZoneInfo destTz = TimeZoneInfo.FindSystemTimeZoneById(destTzId);
    DateTimeOffset dispatchDestOffset = TimeZoneInfo.ConvertTime(dispatchUtc, destTz);

    // Task 06: Deadline calculation
    int deliveryDays = GetDeliveryDays(category);
    DateTime deadlineLocal = CalculateDeadlineLocal(dispatchDestOffset.DateTime, destination, destTz, deliveryDays);
    DateTimeOffset deadlineDestOffset = CreateOffsetFromLocal(deadlineLocal, destTz);
    DateTimeOffset deadlineUtc = deadlineDestOffset.ToUniversalTime();

    // Task 07: Delivered & status
    bool isDelivered = ReadYesNo("Delivered? (Y/N): ");
    DateTimeOffset? deliveryDestOffset = null;
    TimeSpan? tripTime = null;
    string status;

    if (isDelivered)
    {
        while (true)
        {
            string input = ReadTrimmed("Actual delivery (yyyy-MM-dd HH:mm): ");
            if (!DateTime.TryParseExact(
                    input,
                    "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsedDelivery))
            {
                Console.WriteLine("Invalid date or time.");
                continue;
            }

            if (destTz.IsInvalidTime(parsedDelivery))
            {
                Console.WriteLine("This time does not exist. Enter another time.");
                continue;
            }

            DateTimeOffset candidateOffset;
            if (destTz.IsAmbiguousTime(parsedDelivery))
            {
                TimeSpan[] offsets = destTz.GetAmbiguousTimeOffsets(parsedDelivery);
                candidateOffset = new DateTimeOffset(parsedDelivery, offsets[0]);
            }
            else
            {
                candidateOffset = new DateTimeOffset(parsedDelivery, destTz.GetUtcOffset(parsedDelivery));
            }

            DateTimeOffset candidateUtc = candidateOffset.ToUniversalTime();
            if (candidateUtc < dispatchUtc || candidateUtc > currentUtc)
            {
                Console.WriteLine("Delivery time is not possible.");
                continue;
            }

            deliveryDestOffset = candidateOffset;
            tripTime = candidateUtc - dispatchUtc;
            break;
        }

        status = deliveryDestOffset.Value.ToUniversalTime() <= deadlineUtc
            ? "Delivered on Time"
            : "Delivered Late";
    }
    else
    {
        if (currentUtc < dispatchUtc)
            status = "Scheduled";
        else if (currentUtc <= deadlineUtc)
            status = "In Transit";
        else
            status = "Overdue";
    }

    // Update counters
    totalShipments++;
    if (status == "Scheduled") countScheduled++;
    else if (status == "In Transit") countInTransit++;
    else if (status == "Overdue") countOverdue++;
    else if (status == "Delivered on Time") countOnTime++;
    else if (status == "Delivered Late") countLate++;

    if (tripTime.HasValue)
    {
        deliveredCount++;
        totalTripTime += tripTime.Value;
    }

    // Task 08: Shipment Report
    PrintShipmentReport(
        reference,
        customerName,
        origin,
        destination,
        category,
        registeredOffset,
        dispatchOffset,
        dispatchUtc,
        dispatchDestOffset,
        deadlineDestOffset,
        deliveryDestOffset,
        tripTime,
        status);

    // Task 09: Append summary line
    dailySummary.Append(totalShipments)
        .Append(". ")
        .Append(reference)
        .Append(" | ")
        .Append(customerName)
        .Append(" | ")
        .Append(origin).Append(" to ").Append(destination)
        .Append(" | ")
        .AppendLine(status);

    if (!ReadYesNo("Process another shipment? (Y/N): "))
        break;
}

// Print End of Day Summary (Task 09)
dailySummary.Insert(0, $"SHIPMENTS TODAY: {totalShipments}{Environment.NewLine}");
Console.WriteLine();
Console.Write(dailySummary.ToString());
Console.WriteLine($"Scheduled        : {countScheduled}");
Console.WriteLine($"In Transit       : {countInTransit}");
Console.WriteLine($"Overdue          : {countOverdue}");
Console.WriteLine($"Delivered on Time: {countOnTime}");
Console.WriteLine($"Delivered Late   : {countLate}");

if (deliveredCount == 0)
{
    Console.WriteLine("Average trip time: N/A");
}
else
{
    TimeSpan avg = TimeSpan.FromTicks(totalTripTime.Ticks / deliveredCount);
    Console.WriteLine($"Average trip time: {FormatDuration(avg)}");
}

static string ReadTrimmed(string prompt)
{
    Console.Write(prompt);
    return (Console.ReadLine() ?? string.Empty).Trim();
}

static string ReadReference()
{
    while (true)
    {
        string input = ReadTrimmed("Shipment reference: ").ToUpperInvariant();
        if (input.Length == 7 && input.StartsWith("SH-", StringComparison.Ordinal))
        {
            bool ok = true;
            for (int i = 3; i < 7; i++)
            {
                if (!char.IsAsciiDigit(input[i]))
                {
                    ok = false;
                    break;
                }
            }
            if (ok) return input;
        }
        Console.WriteLine("Invalid reference. Use SH- and 4 digits.");
    }
}

static string ReadCustomerName()
{
    while (true)
    {
        string input = ReadTrimmed("Customer name: ");
        if (string.IsNullOrWhiteSpace(input))
        {
            Console.WriteLine("Invalid name. Use letters and spaces only.");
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
            Console.WriteLine("Invalid name. Use letters and spaces only.");
            continue;
        }

        StringBuilder sb = new StringBuilder(input.Length);
        bool newWord = true;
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
                sb.Append(newWord ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
                newWord = false;
            }
        }

        string cleaned = sb.ToString().Trim();
        if (cleaned.Length == 0)
        {
            Console.WriteLine("Invalid name. Use letters and spaces only.");
            continue;
        }
        return cleaned;
    }
}

static string ReadCenter(string prompt)
{
    while (true)
    {
        string input = ReadTrimmed(prompt).ToLowerInvariant();
        if (input == "berlin") return "Berlin";
        if (input == "cairo") return "Cairo";
        if (input == "dubai") return "Dubai";
        Console.WriteLine("Unknown center. Enter Berlin, Cairo or Dubai.");
    }
}

static string ReadDestination(string origin)
{
    while (true)
    {
        string dest = ReadCenter("Destination: ");
        if (dest == origin)
        {
            Console.WriteLine("Destination must be different from origin.");
            continue;
        }
        return dest;
    }
}

static string ReadCategory()
{
    while (true)
    {
        string input = ReadTrimmed("Category (Express / Standard / Heavy Cargo): ").ToLowerInvariant();
        if (input == "express") return "Express";
        if (input == "standard") return "Standard";
        if (input == "heavy cargo") return "Heavy Cargo";
        Console.WriteLine("Unknown category.");
    }
}

static bool ReadYesNo(string prompt)
{
    while (true)
    {
        string input = ReadTrimmed(prompt).ToUpperInvariant();
        if (input == "Y") return true;
        if (input == "N") return false;
        Console.WriteLine("Enter Y or N.");
    }
}

static DateTime ReadLocalDateTime(string datePrompt, string timePrompt, TimeZoneInfo tz)
{
    while (true)
    {
        string dateStr = ReadTrimmed(datePrompt);
        string timeStr = ReadTrimmed(timePrompt);

        if (!DateOnly.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ||
            !TimeOnly.TryParseExact(timeStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time))
        {
            Console.WriteLine("Invalid date or time.");
            continue;
        }

        DateTime local = date.ToDateTime(time);
        if (tz.IsInvalidTime(local))
        {
            Console.WriteLine("This time does not exist. Enter another time.");
            continue;
        }
        if (tz.IsAmbiguousTime(local))
        {
            Console.WriteLine("This time happens twice. Enter another time.");
            continue;
        }
        return local;
    }
}

static DateTimeOffset CreateOffsetFromLocal(DateTime local, TimeZoneInfo tz)
{
    TimeSpan offset = tz.IsAmbiguousTime(local)
        ? tz.GetAmbiguousTimeOffsets(local)[0]
        : tz.GetUtcOffset(local);
    return new DateTimeOffset(local, offset);
}

static string GetCenterTimeZoneId(string center) => center switch
{
    "Berlin" => "Europe/Berlin",
    "Cairo" => "Africa/Cairo",
    "Dubai" => "Asia/Dubai",
    _ => throw new ArgumentException("Unknown center")
};

static (TimeOnly Open, TimeOnly Close, TimeOnly Cutoff) GetHours(string center) => center switch
{
    "Berlin" => (new TimeOnly(8, 0), new TimeOnly(17, 0), new TimeOnly(15, 0)),
    "Cairo" => (new TimeOnly(9, 0), new TimeOnly(16, 0), new TimeOnly(14, 0)),
    "Dubai" => (new TimeOnly(8, 0), new TimeOnly(18, 0), new TimeOnly(16, 0)),
    _ => throw new ArgumentException("Unknown center")
};

static bool IsWorkingDay(string center, DayOfWeek day) => center switch
{
    "Berlin" => day >= DayOfWeek.Monday && day <= DayOfWeek.Friday,
    "Cairo" => day >= DayOfWeek.Sunday && day <= DayOfWeek.Thursday,
    "Dubai" => day != DayOfWeek.Sunday,
    _ => false
};

static DateTime NextWorkingDay(string center, DateTime date)
{
    DateTime d = date.Date.AddDays(1);
    while (!IsWorkingDay(center, d.DayOfWeek))
        d = d.AddDays(1);
    return d;
}

static DateTime CalculateDispatchLocal(DateTime regLocal, string origin, TimeZoneInfo originTz)
{
    var (open, _, cutoff) = GetHours(origin);
    TimeOnly time = TimeOnly.FromDateTime(regLocal);

    if (!IsWorkingDay(origin, regLocal.DayOfWeek))
    {
        DateTime nextDay = NextWorkingDay(origin, regLocal);
        return EnsureValidLocal(nextDay.Date.Add(open.ToTimeSpan()), originTz);
    }

    if (time < open)
        return EnsureValidLocal(regLocal.Date.Add(open.ToTimeSpan()), originTz);

    if (time <= cutoff)
        return regLocal;

    DateTime nextWork = NextWorkingDay(origin, regLocal);
    return EnsureValidLocal(nextWork.Date.Add(open.ToTimeSpan()), originTz);
}

static int GetDeliveryDays(string category) => category switch
{
    "Express" => 1,
    "Standard" => 3,
    "Heavy Cargo" => 5,
    _ => 1
};

static DateTime CalculateDeadlineLocal(DateTime dispatchDestLocal, string destination, TimeZoneInfo destTz, int days)
{
    var (_, close, _) = GetHours(destination);
    DateTime current = dispatchDestLocal.Date;
    int counted = 0;

    while (counted < days)
    {
        current = current.AddDays(1);
        if (IsWorkingDay(destination, current.DayOfWeek))
            counted++;
    }

    return EnsureValidLocal(current.Date.Add(close.ToTimeSpan()), destTz);
}

static DateTime EnsureValidLocal(DateTime dt, TimeZoneInfo tz)
{
    while (tz.IsInvalidTime(dt))
        dt = dt.AddMinutes(1);
    return dt;
}

static string FormatDuration(TimeSpan ts)
{
    int days = (int)ts.TotalDays;
    int hours = ts.Hours;
    int minutes = ts.Minutes;
    string dayLabel = days == 1 ? "day" : "days";
    return $"{days} {dayLabel}, {hours} hours, {minutes} minutes";
}

static void PrintShipmentReport(
    string reference,
    string customer,
    string origin,
    string destination,
    string category,
    DateTimeOffset registeredOrigin,
    DateTimeOffset dispatchOrigin,
    DateTimeOffset dispatchUtc,
    DateTimeOffset dispatchDest,
    DateTimeOffset deadlineDest,
    DateTimeOffset? deliveredDest,
    TimeSpan? tripTime,
    string status)
{
    StringBuilder sb = new StringBuilder();
    sb.AppendLine("SHIPMENT REPORT");
    AppendAligned(sb, "Reference", reference);
    AppendAligned(sb, "Customer", customer);
    AppendAligned(sb, "Route", $"{origin} to {destination}");
    AppendAligned(sb, "Category", category);
    AppendAligned(sb, "Registered", $"{registeredOrigin:yyyy-MM-dd HH:mm} ({origin})");
    AppendAligned(sb, "Dispatch", $"{dispatchOrigin:yyyy-MM-dd HH:mm} ({origin})");
    AppendAligned(sb, "Dispatch UTC", $"{dispatchUtc:yyyy-MM-dd HH:mm} UTC");
    AppendAligned(sb, "Destination Time", $"{dispatchDest:yyyy-MM-dd HH:mm} ({destination})");
    AppendAligned(sb, "Deadline", $"{deadlineDest:yyyy-MM-dd HH:mm} ({destination})");

    if (deliveredDest.HasValue && tripTime.HasValue)
    {
        AppendAligned(sb, "Delivered", $"{deliveredDest.Value:yyyy-MM-dd HH:mm} ({destination})");
        AppendAligned(sb, "Trip Time", FormatDuration(tripTime.Value));
    }
    else
    {
        AppendAligned(sb, "Delivered", "not delivered yet");
    }

    AppendAligned(sb, "Status", status);
    Console.WriteLine(sb.ToString());
}

static void AppendAligned(StringBuilder sb, string label, string value)
{
    const int labelWidth = 16;
    sb.Append(label.PadRight(labelWidth)).Append(": ").AppendLine(value);
}
