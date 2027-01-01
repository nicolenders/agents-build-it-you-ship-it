using Microsoft.EntityFrameworkCore;
using Tracker.Api.Activities;
using Tracker.Api.KeyFigures;
using Tracker.Api.People;
using Tracker.Api.Common;

namespace Tracker.Api.Data;

/// <summary>Invented people and figures. Dates are relative to today, so the demo never looks old.</summary>
public sealed class DemoData(TrackerDb db, Calendar calendar)
{
    private static readonly Person[] People =
    [
        Invented(1, "Mia Muster", Role.Lead),
        Invented(2, "Ida Probe", Role.Lead),
        Invented(3, "Tom Beispiel", Role.Contributor),
        Invented(4, "Lars Entwurf", Role.Contributor),
        Invented(5, "Vera Vorlage", Role.Viewer),
    ];

    public async Task AddIfEmptyAsync(CancellationToken cancel)
    {
        if (!await db.People.AnyAsync(cancel))
        {
            Add();
            await db.SaveChangesAsync(cancel);
        }
    }

    public async Task ResetAsync(CancellationToken cancel)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        await db.KeyFigures.ExecuteDeleteAsync(cancel);
        await db.Activities.ExecuteDeleteAsync(cancel);
        await db.People.ExecuteDeleteAsync(cancel);
        Add();
        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
    }

    private static Person Invented(int number, string name, Role role) =>
        new() { Id = new Guid(number, 0, 0, new byte[8]), Name = name, Role = role };

    private void Add()
    {
        var (today, month) = (calendar.Today, calendar.ThisMonth);
        var (mia, ida, tom, lars) = (People[0].Id, People[1].Id, People[2].Id, People[3].Id);
        db.People.AddRange(People.Select(p => new Person { Id = p.Id, Name = p.Name, Role = p.Role }));

        var training = new Activity
        {
            Title = "Prompt training",
            Description = "Two hours for every team: what works, what does not, and which data must stay out.",
            Stream = Workstream.Training,
            State = ActivityState.Active,
            StartsOn = today.AddMonths(-4),
            EndsOn = today.AddMonths(3),
            Progress = 45,
            AccountableId = mia,
            ContributorIds = [tom, lars],
            Links = ["https://learn.microsoft.com/training/"],
            Milestones =
            {
                new Milestone { Title = "Trainers found", DueOn = today.AddMonths(-3), ReachedOn = today.AddMonths(-3).AddDays(2) },
                new Milestone { Title = "Material ready", DueOn = today.AddDays(5) },
            },
            Results =
            {
                new ActivityResult { Text = "The sales team shares its best prompts every week", Date = today.AddDays(-50) },
                new ActivityResult { Text = "Three teams asked for a second session", Date = today.AddDays(-12) },
            },
        };
        var meetings = new Activity
        {
            Title = "Meeting summaries pilot",
            Description = "Two departments test automatic summaries for internal meetings.",
            Stream = Workstream.Tools,
            State = ActivityState.Active,
            StartsOn = today.AddMonths(-3),
            EndsOn = today.AddMonths(1),
            Progress = 70,
            AccountableId = tom,
            ContributorIds = [ida],
            Milestones = { new Milestone { Title = "Pilot finished", DueOn = today.AddDays(-7) } },
        };
        var ideas = new Activity
        {
            Title = "Idea workshop",
            Description = "Collect ideas from all departments and choose three to test.",
            Stream = Workstream.Processes,
            State = ActivityState.Planned,
            StartsOn = today.AddDays(20),
            EndsOn = today.AddMonths(2),
            Progress = 0,
            AccountableId = lars,
        };
        var rules = new Activity
        {
            Title = "Guidelines for AI use",
            Description = "One page that everybody understands.",
            Stream = Workstream.Governance,
            State = ActivityState.Done,
            StartsOn = today.AddMonths(-6),
            EndsOn = today.AddMonths(-2),
            Progress = 100,
            AccountableId = mia,
            Results = { new ActivityResult { Text = "The guidelines are part of the onboarding", Date = today.AddDays(-55) } },
        };
        var translation = new Activity
        {
            Title = "Translation of contracts",
            Description = "Stopped, because the quality was not good enough for legal texts.",
            Stream = Workstream.Tools,
            State = ActivityState.Stopped,
            StartsOn = today.AddMonths(-5),
            EndsOn = today.AddMonths(-3),
            Progress = 30,
            AccountableId = tom,
        };
        var academy = new Activity
        {
            Title = "Learning videos",
            Description = "Short videos for people who cannot join the training.",
            Stream = Workstream.Training,
            State = ActivityState.Planned,
            StartsOn = today.AddMonths(1),
            EndsOn = today.AddMonths(5),
            Progress = 0,
            AccountableId = lars,
        };
        db.Activities.AddRange(training, meetings, ideas, rules, translation, academy);

        db.KeyFigures.AddRange(
            Figure(training, "People trained", "%", 20, 80, mia, (-3, 31), (-2, 44), (-1, 58)),
            Figure(meetings, "Hours saved", "h", 0, 120, ida, (-2, 41), (-1, 72.5m)),
            Figure(ideas, "Ideas tested", "ideas", 0, 3, mia));

        KeyFigure Figure(Activity activity, string name, string unit, decimal baseline, decimal target, Guid by, params (int Month, decimal Value)[] values)
        {
            var figure = new KeyFigure { ActivityId = activity.Id, Name = name, Unit = unit, Baseline = baseline, Target = target };
            figure.Values.AddRange(values.Select(v => new MonthlyValue { Month = month.AddMonths(v.Month), Value = v.Value, RecordedById = by }));
            return figure;
        }
    }
}
