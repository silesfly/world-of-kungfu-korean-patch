// Shared by both audit tools: tools/DisplayAudit (static IL checks) and
// tools/RuntimeChecks (live Harmony checks). One implementation so both report
// the same pass/fail format and exit codes.

using System;
using System.Collections.Generic;

internal sealed class Report
{
    private int _passed;
    private readonly List<string> _failures = new List<string>();
    private readonly List<string> _notes = new List<string>();

    internal void Pass()
    {
        _passed++;
    }

    internal void Pass(string note)
    {
        _passed++;
        _notes.Add("PASS " + note);
    }

    internal void Fail(string message)
    {
        _failures.Add(message);
    }

    internal void Note(string message)
    {
        _notes.Add("     " + message);
    }

    internal int Finish(string title)
    {
        Console.WriteLine($"== {title} ==");
        foreach (var note in _notes)
            Console.WriteLine(note);
        foreach (var failure in _failures)
            Console.WriteLine("FAIL " + failure);
        Console.WriteLine($"checks passed: {_passed}, failed: {_failures.Count}");
        return _failures.Count == 0 ? 0 : 1;
    }
}
