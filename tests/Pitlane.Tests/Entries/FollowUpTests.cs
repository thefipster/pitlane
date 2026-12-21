using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

/// <summary>Follow-up links between entries and the thread view (SPEC §2.3).</summary>
public sealed class FollowUpTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private EntryThreadService _threads = null!;
    private TimelineService _timeline = null!;
    private int _golf;
    private int _zoe;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _threads = _scope.ServiceProvider.GetRequiredService<EntryThreadService>();
        _timeline = _scope.ServiceProvider.GetRequiredService<TimelineService>();
        _golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        _zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private static EntryInput Input(
        string? title, decimal amount, int? follows = null, int day = 12, EntryCategory category = EntryCategory.Repair) => new()
        {
            Date = new DateOnly(2026, 9, day),
            Category = category,
            Title = title,
            Amount = amount,
            FollowsEntryId = follows,
        };

    [Fact]
    public async Task An_entry_can_follow_up_on_an_entry_of_the_same_car()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection));

        var stored = await _entries.GetAsync(repair);

        Assert.Equal(inspection, stored!.FollowsEntryId);
        Assert.Equal(inspection, EntryInput.From(stored).FollowsEntryId);
    }

    [Fact]
    public async Task Linking_to_an_entry_of_another_car_is_rejected()
    {
        var zoeEntry = await _entries.AddAsync(_zoe, Input("Charging", 12m));

        await Assert.ThrowsAsync<ValidationException>(() => _entries.AddAsync(_golf, Input("Repair", 100m, follows: zoeEntry)));

        var golfEntry = await _entries.AddAsync(_golf, Input("Repair", 100m));
        await Assert.ThrowsAsync<ValidationException>(() => _entries.UpdateAsync(golfEntry, Input("Repair", 100m, follows: zoeEntry)));
    }

    [Fact]
    public async Task Linking_to_a_missing_entry_is_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _entries.AddAsync(_golf, Input("Repair", 100m, follows: 9999)));
    }

    [Fact]
    public async Task Any_link_that_would_create_a_cycle_is_rejected()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection));
        var reinspection = await _entries.AddAsync(_golf, Input("Partial re-inspection", 27.90m, follows: repair));

        await Assert.ThrowsAsync<ValidationException>(() => _entries.UpdateAsync(inspection, Input("Main inspection, failed", 138.50m, follows: inspection)));
        await Assert.ThrowsAsync<ValidationException>(() => _entries.UpdateAsync(inspection, Input("Main inspection, failed", 138.50m, follows: repair)));
        await Assert.ThrowsAsync<ValidationException>(() => _entries.UpdateAsync(inspection, Input("Main inspection, failed", 138.50m, follows: reinspection)));

        Assert.Null((await _entries.GetAsync(inspection))!.FollowsEntryId);
    }

    [Fact]
    public async Task An_entry_can_have_several_follow_ups_and_any_date()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m, day: 12));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));
        var earlier = await _entries.AddAsync(_golf, Input("Wiper blades", 25m, follows: inspection, day: 1));

        Assert.Equal(inspection, (await _entries.GetAsync(repair))!.FollowsEntryId);
        Assert.Equal(inspection, (await _entries.GetAsync(earlier))!.FollowsEntryId);
    }

    [Fact]
    public async Task Deleting_an_entry_unlinks_and_keeps_its_follow_ups()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection));
        var wipers = await _entries.AddAsync(_golf, Input("Wiper blades", 25m, follows: inspection));

        await _entries.DeleteAsync(inspection);

        Assert.Null(await _entries.GetAsync(inspection));
        Assert.Null((await _entries.GetAsync(repair))!.FollowsEntryId);
        Assert.Null((await _entries.GetAsync(wipers))!.FollowsEntryId);
    }

    [Fact]
    public async Task The_thread_view_shows_the_whole_tree_from_any_member_with_its_total()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m, day: 12));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));
        var reinspection = await _entries.AddAsync(_golf, Input("Partial re-inspection", 27.90m, follows: repair, day: 26));
        var refund = await _entries.AddAsync(_golf, Input("Goodwill refund", -50m, follows: inspection, day: 28));
        await _entries.AddAsync(_golf, Input("Full tank", 70.12m, day: 24));

        foreach (var member in new[] { inspection, repair, reinspection, refund })
        {
            var thread = await _threads.GetAsync(member);

            Assert.NotNull(thread);
            Assert.Equal(inspection, thread.Root.Entry.Id);
            Assert.Equal([repair, refund], thread.Root.FollowUps.Select(n => n.Entry.Id));
            Assert.Equal([reinspection], thread.Root.FollowUps[0].FollowUps.Select(n => n.Entry.Id));
            Assert.Equal(4, thread.Count);
            Assert.Equal(529.20m, thread.Total);
        }
    }

    [Fact]
    public async Task An_entry_without_links_is_a_thread_of_one()
    {
        var tank = await _entries.AddAsync(_golf, Input("Full tank", 70.12m));

        var thread = await _threads.GetAsync(tank);

        Assert.Equal(tank, thread!.Root.Entry.Id);
        Assert.Empty(thread.Root.FollowUps);
        Assert.Equal(1, thread.Count);
        Assert.Equal(70.12m, thread.Total);
    }

    [Fact]
    public async Task The_thread_of_a_missing_entry_is_null()
    {
        Assert.Null(await _threads.GetAsync(9999));
    }

    [Fact]
    public async Task The_timeline_traces_threads_and_summarises_them_on_the_root_row()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m, day: 12));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));
        var tank = await _entries.AddAsync(_golf, Input("Full tank", 70.12m, day: 24));
        var reinspection = await _entries.AddAsync(_golf, Input("Partial re-inspection", 27.90m, follows: repair, day: 26));
        var later = await _entries.AddAsync(_golf, Input("Car wash", 15m, day: 28));

        var rows = (await _timeline.GetAsync(_golf)).Entries.ToDictionary(r => r.Entry.Id);

        Assert.Equal("Front brake discs", rows[reinspection].FollowsTitle);
        Assert.Equal("Main inspection, failed", rows[repair].FollowsTitle);
        Assert.Null(rows[inspection].FollowsTitle);

        Assert.Equal(new ThreadSummary(inspection, 3, 579.20m), rows[inspection].ThreadSummary);
        Assert.Null(rows[repair].ThreadSummary);
        Assert.Null(rows[tank].ThreadSummary);

        // Newest first: car wash, re-inspection, full tank, brake discs, inspection.
        Assert.Equal(new ThreadTrace(IsMember: false, LineAbove: false, LineBelow: false), rows[later].Trace);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: false, LineBelow: true), rows[reinspection].Trace);
        Assert.Equal(new ThreadTrace(IsMember: false, LineAbove: true, LineBelow: true), rows[tank].Trace);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: true, LineBelow: true), rows[repair].Trace);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: true, LineBelow: false), rows[inspection].Trace);
    }

    [Fact]
    public async Task A_follow_up_of_an_untitled_entry_names_its_category()
    {
        var inspection = await _entries.AddAsync(_golf, Input(title: null, 138.50m, day: 12, category: EntryCategory.Inspection));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));

        var rows = (await _timeline.GetAsync(_golf)).Entries.ToDictionary(r => r.Entry.Id);

        Assert.Equal("Inspection", rows[repair].FollowsTitle);
    }

    [Fact]
    public async Task A_category_filtered_timeline_keeps_thread_info_from_all_of_the_cars_entries()
    {
        var inspectionInput = Input("Main inspection, failed", 138.50m, day: 12);
        inspectionInput.Category = EntryCategory.Inspection;
        var inspection = await _entries.AddAsync(_golf, inspectionInput);
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));
        var reinspectionInput = Input("Partial re-inspection", 27.90m, follows: repair, day: 26);
        reinspectionInput.Category = EntryCategory.Inspection;
        var reinspection = await _entries.AddAsync(_golf, reinspectionInput);

        var repairs = (await _timeline.GetAsync(_golf, EntryCategory.Repair)).Entries.ToList();
        var inspections = (await _timeline.GetAsync(_golf, EntryCategory.Inspection)).Entries.ToDictionary(r => r.Entry.Id);

        var row = Assert.Single(repairs);
        Assert.Equal("Main inspection, failed", row.FollowsTitle);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: false, LineBelow: false), row.Trace);

        Assert.Equal(new ThreadSummary(inspection, 3, 579.20m), inspections[inspection].ThreadSummary);
        Assert.Equal("Front brake discs", inspections[reinspection].FollowsTitle);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: false, LineBelow: true), inspections[reinspection].Trace);
        Assert.Equal(new ThreadTrace(IsMember: true, LineAbove: true, LineBelow: false), inspections[inspection].Trace);
    }

    [Fact]
    public async Task Follow_up_candidates_are_the_cars_entries_newest_first_except_the_entry_and_its_follow_ups()
    {
        var inspection = await _entries.AddAsync(_golf, Input("Main inspection, failed", 138.50m, day: 12));
        var repair = await _entries.AddAsync(_golf, Input("Front brake discs", 412.80m, follows: inspection, day: 19));
        var reinspection = await _entries.AddAsync(_golf, Input("Partial re-inspection", 27.90m, follows: repair, day: 26));
        var tank = await _entries.AddAsync(_golf, Input("Full tank", 70.12m, day: 24));
        await _entries.AddAsync(_zoe, Input("Charging", 12m));

        var forNew = await _threads.GetFollowUpCandidatesAsync(_golf, entryId: null);
        var forRepair = await _threads.GetFollowUpCandidatesAsync(_golf, entryId: repair);

        Assert.Equal([reinspection, tank, repair, inspection], forNew.Select(e => e.Id));
        Assert.Equal([tank, inspection], forRepair.Select(e => e.Id));
    }
}
