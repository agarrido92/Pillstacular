
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using Pillstacular.Models;

namespace Pillstacular.Services;

public class CsvBackupService
{
    private readonly DatabaseService _database;
    private static readonly CultureInfo Culture =
        CultureInfo.InvariantCulture;

    private static readonly string[] MedicationHeader =
    {
        "Id", "Name", "Nickname", "Strength", "Unit",
        "Form", "DefaultQuantity", "IsAsNeeded", "IsActive"
    };

    private static readonly string[] HistoryHeader =
    {
        "Id", "MedicationId", "MedicationName",
        "Nickname", "TakenAt", "QuantityTaken"
    };

    private static readonly string[] ScheduleHeader =
    {
        "Id", "MedicationId", "MedicationName",
        "Nickname", "ScheduledTime", "Quantity",
        "DaysOfWeek"
    };

    public CsvBackupService(DatabaseService database)
    {
        _database = database;
    }

    public async Task<string> ExportAsync()
    {
        var medications = await _database.GetMedicationsAsync();

        var medicationRows = new List<string[]>
        {
            MedicationHeader
        };

        var historyRows = new List<string[]>
        {
            HistoryHeader
        };

        var scheduleRows = new List<string[]>
        {
            ScheduleHeader
        };

        foreach (var medication in medications.OrderBy(m => m.Id))
        {
            medicationRows.Add(new[]
            {
                Number(medication.Id),
                medication.Name,
                medication.Nickname ?? "",
                Number(medication.Strength),
                medication.Unit ?? "",
                medication.Form.ToString(),
                Number(medication.DefaultQuantity),
                medication.IsAsNeeded.ToString(),
                medication.IsActive.ToString()
            });

            var entries = await _database.GetEntriesAsync(
                medication.Id);

            foreach (var entry in entries.OrderBy(e => e.TakenAt))
            {
                historyRows.Add(new[]
                {
                    Number(entry.Id),
                    Number(medication.Id),
                    medication.Name,
                    medication.Nickname ?? "",
                    entry.TakenAt.ToString("O", Culture),
                    Number(entry.QuantityTaken)
                });
            }

            var schedules = await _database.GetSchedulesAsync(
                medication.Id);

            foreach (var schedule in schedules.OrderBy(s => s.Id))
            {
                scheduleRows.Add(new[]
                {
                    Number(schedule.Id),
                    Number(medication.Id),
                    medication.Name,
                    medication.Nickname ?? "",
                    schedule.ScheduledTime.ToString("c", Culture),
                    Number(schedule.Quantity),
                    schedule.DaysOfWeek ?? ""
                });
            }
        }

        string path = Path.Combine(
            Microsoft.Maui.Storage.FileSystem.CacheDirectory,
            $"Pillstacular_Backup_{DateTime.Now:yyyyMMdd_HHmmss_fff}.zip");

        await using (var stream = new FileStream(
            path, FileMode.CreateNew, FileAccess.Write))
        using (var archive = new ZipArchive(
            stream, ZipArchiveMode.Create))
        {
            await WriteCsvAsync(
                archive, "Medications.csv", medicationRows);

            await WriteCsvAsync(
                archive, "IntakeHistory.csv", historyRows);

            await WriteCsvAsync(
                archive, "Schedules.csv", scheduleRows);
        }

        return path;
    }

    public async Task<(int medications, int schedules, int entries)>
        ImportAsync(Stream input)
    {
        var medications = new List<Medication>();
        var schedules = new List<MedicationSchedule>();
        var entries = new List<MedicationEntry>();

        using var archive = new ZipArchive(
            input, ZipArchiveMode.Read, leaveOpen: true);

        string[] expected =
        {
            "Medications.csv",
            "IntakeHistory.csv",
            "Schedules.csv"
        };

        if (archive.Entries.Count != expected.Length ||
            archive.Entries.Any(e =>
                !expected.Contains(e.FullName,
                    StringComparer.Ordinal)))
        {
            throw new InvalidDataException(
                "The ZIP must contain exactly Medications.csv, " +
                "IntakeHistory.csv, and Schedules.csv.");
        }

        const long maxCsvSize = 20 * 1024 * 1024;

        if (archive.Entries.Any(e =>
            e.Length > maxCsvSize))
        {
            throw new InvalidDataException(
                "A CSV file exceeds the supported backup size.");
        }

        var medicationRows = await ReadCsvAsync(
            archive.GetEntry("Medications.csv")!,
            MedicationHeader);

        var historyRows = await ReadCsvAsync(
            archive.GetEntry("IntakeHistory.csv")!,
            HistoryHeader);

        var scheduleRows = await ReadCsvAsync(
            archive.GetEntry("Schedules.csv")!,
            ScheduleHeader);

        foreach (var row in medicationRows)
        {
            var form = Enum.TryParse<MedicationForm>(
                row[5], false, out var parsedForm)
                ? parsedForm
                : throw new InvalidDataException(
                    "Invalid medication form.");

            if (!Enum.IsDefined(typeof(MedicationForm), form))
                throw new InvalidDataException(
                    "Invalid medication form.");

            double strength = ParseDouble(row[3]);
            double quantity = ParseDouble(row[6]);

            if (strength < 0 || quantity <= 0 ||
                string.IsNullOrWhiteSpace(row[1]))
            {
                throw new InvalidDataException(
                    "Invalid medication details.");
            }

            medications.Add(new Medication
            {
                Id = ParseId(row[0]),
                Name = row[1],
                Nickname = row[2],
                Strength = strength,
                Unit = row[4],
                Form = form,
                DefaultQuantity = quantity,
                IsAsNeeded = ParseBool(row[7]),
                IsActive = ParseBool(row[8])
            });
        }

        foreach (var row in historyRows)
        {
            if (!DateTime.TryParseExact(
                row[4], "O", Culture,
                DateTimeStyles.RoundtripKind,
                out DateTime takenAt))
            {
                throw new InvalidDataException(
                    "Invalid intake date or time.");
            }

            double quantity = ParseDouble(row[5]);

            if (quantity <= 0)
                throw new InvalidDataException(
                    "Invalid intake quantity.");

            entries.Add(new MedicationEntry
            {
                Id = ParseId(row[0]),
                MedicationId = ParseId(row[1]),
                TakenAt = takenAt,
                QuantityTaken = quantity
            });
        }

        foreach (var row in scheduleRows)
        {
            if (!TimeSpan.TryParseExact(
                row[4], "c", Culture,
                out TimeSpan scheduledTime) ||
                scheduledTime < TimeSpan.Zero ||
                scheduledTime >= TimeSpan.FromDays(1))
            {
                throw new InvalidDataException(
                    "Invalid scheduled time.");
            }

            double quantity = ParseDouble(row[5]);

            if (quantity <= 0)
                throw new InvalidDataException(
                    "Invalid scheduled quantity.");

            schedules.Add(new MedicationSchedule
            {
                Id = ParseId(row[0]),
                MedicationId = ParseId(row[1]),
                ScheduledTime = scheduledTime,
                Quantity = quantity,
                DaysOfWeek = row[6]
            });
        }

        CheckUnique(medications.Select(m => m.Id));
        CheckUnique(entries.Select(e => e.Id));
        CheckUnique(schedules.Select(s => s.Id));

        var medicationMap = medications.ToDictionary(m => m.Id);

        foreach (var row in historyRows)
        {
            int medicationId = ParseId(row[1]);

            if (!medicationMap.TryGetValue(
                    medicationId, out var medication) ||
                row[2] != medication.Name ||
                row[3] != medication.Nickname)
            {
                throw new InvalidDataException(
                    "An intake record has inconsistent medication information.");
            }
        }

        foreach (var row in scheduleRows)
        {
            int medicationId = ParseId(row[1]);

            if (!medicationMap.TryGetValue(
                    medicationId, out var medication) ||
                row[2] != medication.Name ||
                row[3] != medication.Nickname)
            {
                throw new InvalidDataException(
                    "A schedule has inconsistent medication information.");
            }
        }

        // No database changes occur until all validation succeeds.
        await _database.ReplaceAllDataAsync(
            medications, schedules, entries);

        return (
            medications.Count,
            schedules.Count,
            entries.Count);
    }

    private static async Task WriteCsvAsync(
        ZipArchive archive,
        string filename,
        IEnumerable<string[]> rows)
    {
        var entry = archive.CreateEntry(
            filename, CompressionLevel.Optimal);

        await using var stream = entry.Open();
        await using var writer = new StreamWriter(
            stream, new UTF8Encoding(true));

        foreach (var row in rows)
        {
            await writer.WriteLineAsync(
                string.Join(",", row.Select(Escape)));
        }
    }

    private static async Task<List<string[]>> ReadCsvAsync(
        ZipArchiveEntry entry,
        string[] expectedHeader)
    {
        var result = new List<string[]>();

        using var stream = entry.Open();
        using var reader = new StreamReader(
            stream, Encoding.UTF8, true);

        using var parser = new TextFieldParser(reader);

        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;

        try
        {
            var header = parser.ReadFields();

            if (header == null ||
                !header.SequenceEqual(expectedHeader))
            {
                throw new InvalidDataException(
                    $"Invalid columns in {entry.Name}.");
            }

            while (!parser.EndOfData)
            {
                var fields = parser.ReadFields();

                if (fields == null ||
                    fields.Length != expectedHeader.Length)
                {
                    throw new InvalidDataException(
                        $"Invalid row in {entry.Name}.");
                }

                result.Add(fields);
            }
        }
        catch (MalformedLineException ex)
        {
            throw new InvalidDataException(
                $"Malformed CSV in {entry.Name}.", ex);
        }

        return await Task.FromResult(result);
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') ||
            value.Contains('"') ||
            value.Contains('\r') ||
            value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    private static string Number(int value) =>
        value.ToString(Culture);

    private static string Number(double value) =>
        value.ToString("R", Culture);

    private static int ParseId(string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer,
            Culture, out int id) || id <= 0)
        {
            throw new InvalidDataException("Invalid record ID.");
        }

        return id;
    }

    private static double ParseDouble(string value)
    {
        if (!double.TryParse(value, NumberStyles.Float,
            Culture, out double number) ||
            !double.IsFinite(number))
        {
            throw new InvalidDataException(
                "Invalid numeric value.");
        }

        return number;
    }

    private static bool ParseBool(string value)
    {
        if (!bool.TryParse(value, out bool result))
            throw new InvalidDataException(
                "Invalid true/false value.");

        return result;
    }

    private static void CheckUnique(IEnumerable<int> ids)
    {
        var values = ids.ToList();

        if (values.Count != values.Distinct().Count())
            throw new InvalidDataException(
                "Duplicate record IDs found.");
    }
}
