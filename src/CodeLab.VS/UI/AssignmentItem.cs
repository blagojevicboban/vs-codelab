// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.Globalization;
using CodeLab.Core;

namespace CodeLab.VS.UI;

/// <summary>A line of the list of assignments.</summary>
public sealed class AssignmentItem
{
    public AssignmentItem(Assignment assignment) => Assignment = assignment;

    public Assignment Assignment { get; }

    public string Course => Assignment.Course;

    public string Name => Assignment.Name;

    /// <summary>Language, state, tests, grade, comments and due date in one line.</summary>
    public string Summary
    {
        get
        {
            var parts = new List<string> { Language };
            parts.Add(Assignment.CanGrade ? Strings.Get("ToGrade", Assignment.ToGrade) : StatusOf(Assignment.Status));
            if (Assignment.TestsTotal > 0)
            {
                parts.Add(Strings.Get("Tests", Assignment.TestsPassed, Assignment.TestsTotal));
            }
            if (Assignment.Grade.Length > 0)
            {
                parts.Add(Strings.Get("Grade", Assignment.Grade));
            }
            if (Assignment.Comments > 0)
            {
                parts.Add(Strings.Get("Comments", Assignment.Comments));
            }
            if (Assignment.DueDate > 0)
            {
                var due = DateTimeOffset.FromUnixTimeSeconds(Assignment.DueDate).LocalDateTime;
                parts.Add(Strings.Get("Due", due.ToString("g", CultureInfo.CurrentCulture)));
            }
            return string.Join(" · ", parts);
        }
    }

    private string Language => Assignment.Lang switch
    {
        "csharp" => Assignment.Desktop ? "C# (desktop)" : "C#",
        "cpp" => "C++",
        "c" => "C",
        "mysql" => "SQL",
        "javascript" => "JavaScript",
        "typescript" => "TypeScript",
        { Length: > 0 } lang => char.ToUpperInvariant(lang[0]) + lang.Substring(1),
        _ => "",
    };

    internal static string StatusOf(string status) => Strings.Get(status switch
    {
        "submitted" => "Submitted",
        "draft" => "Draft",
        "reopened" => "StatusReopened",
        _ => "StatusNew",
    });

    public bool Matches(string search) =>
        CultureInfo.CurrentCulture.CompareInfo.IndexOf(Course + " " + Name, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
