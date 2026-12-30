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

/// <summary>A line of the list of projects of the students.</summary>
public sealed class SubmissionItem
{
    public SubmissionItem(Submission submission) => Submission = submission;

    public Submission Submission { get; }

    public string Name => Submission.FullName;

    /// <summary>State, grade, tests, comments and time in one line.</summary>
    public string Summary
    {
        get
        {
            var parts = new List<string> { Submission.ToGrade ? Strings.Get("WaitsForGrade") : AssignmentItem.StatusOf(Submission.Status) };
            if (Submission.Grade.Length > 0)
            {
                parts.Add(Strings.Get("Grade", Submission.Grade));
            }
            if (Submission.TestsTotal > 0)
            {
                parts.Add(Strings.Get("Tests", Submission.TestsPassed, Submission.TestsTotal));
            }
            if (Submission.Comments > 0)
            {
                parts.Add(Strings.Get("Comments", Submission.Comments));
            }
            parts.Add(DateTimeOffset.FromUnixTimeSeconds(Submission.LastModified).LocalDateTime.ToString("g", CultureInfo.CurrentCulture));
            return string.Join(" · ", parts);
        }
    }
}
