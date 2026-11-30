using ChurchSlides.Domain.Editing;

namespace ChurchSlides.Domain.Tests;

/// <summary>The editor's snapshot undo (D-2, ARCH 8.2, C2.3a).</summary>
public class UndoHistoryTests
{
    private static UndoHistory<string, int> New(string start = "v0", int capacity = 100)
    {
        var history = new UndoHistory<string, int>(capacity, v => v);
        history.Reset(start, 0);
        return history;
    }

    [Fact]
    public void SAFE_003_a_new_history_has_nothing_to_undo_or_redo()
    {
        var history = New();
        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.Null(history.Undo());
        Assert.Null(history.Redo());
        Assert.Equal(new UndoSnapshot<string, int>("v0", 0), history.Current);
    }

    [Fact]
    public void SAFE_003_undo_and_redo_step_through_recorded_values_with_their_carets()
    {
        var history = New();
        Assert.True(history.Record("v1", 1));
        Assert.True(history.Record("v2", 2));

        Assert.Equal(new UndoSnapshot<string, int>("v1", 1), history.Undo());
        Assert.Equal(new UndoSnapshot<string, int>("v0", 0), history.Undo());
        Assert.False(history.CanUndo);
        Assert.Equal(new UndoSnapshot<string, int>("v1", 1), history.Redo());
        Assert.Equal(new UndoSnapshot<string, int>("v2", 2), history.Redo());
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void SAFE_003_record_after_undo_clears_redo()
    {
        var history = New();
        history.Record("v1", 1);
        history.Undo();
        history.Record("v2", 2);
        Assert.False(history.CanRedo);
        Assert.Equal(new UndoSnapshot<string, int>("v0", 0), history.Undo());
    }

    [Fact]
    public void SAFE_003_recording_the_same_value_only_updates_the_caret_and_keeps_redo()
    {
        var history = New();
        history.Record("v1", 1);
        history.Undo();
        Assert.False(history.Record("v0", 7));
        Assert.True(history.CanRedo);
        Assert.Equal(new UndoSnapshot<string, int>("v0", 7), history.Current);
    }

    [Fact]
    public void SAFE_003_values_compare_by_the_callers_key()
    {
        var history = new UndoHistory<string, int>(100, v => v.ToUpperInvariant());
        history.Reset("abc", 0);
        Assert.False(history.Record("ABC", 3));
        Assert.Equal(new UndoSnapshot<string, int>("ABC", 3), history.Current);
    }

    [Fact]
    public void SAFE_003_the_capacity_drops_the_oldest_steps()
    {
        var history = New(capacity: 100);
        for (var i = 1; i <= 150; i++) history.Record("v" + i, i);

        var steps = 0;
        UndoSnapshot<string, int>? last = null;
        while (history.Undo() is { } snapshot)
        {
            last = snapshot;
            steps++;
        }
        Assert.Equal(99, steps); // 100 snapshots kept: the current one and 99 to go back to
        Assert.Equal("v51", last!.Value);
    }

    [Fact]
    public void SAFE_003_at_least_fifty_steps_can_be_undone()
    {
        var history = New();
        for (var i = 1; i <= 60; i++) history.Record("v" + i, i);
        for (var i = 59; i >= 0; i--) Assert.Equal("v" + i, history.Undo()!.Value);
    }

    [Fact]
    public void SAFE_003_reset_forgets_everything()
    {
        var history = New();
        history.Record("v1", 1);
        history.Undo();
        history.Reset("x", 5);
        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.Equal(new UndoSnapshot<string, int>("x", 5), history.Current);
    }
}
