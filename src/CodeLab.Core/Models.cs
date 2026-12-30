// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CodeLab.Core;

/// <summary>A file of a project: a name with / between folders, and the text.</summary>
public sealed class ProjectFile
{
    public ProjectFile(string name, string text)
    {
        Name = name;
        Text = text;
    }

    [JsonProperty("name")]
    public string Name { get; }

    [JsonProperty("text")]
    public string Text { get; }
}

/// <summary>An assignment and the state of the submission, as the web services of Moodle give them.</summary>
public class Assignment
{
    [JsonProperty("cmid")] public int CmId { get; set; }
    [JsonProperty("courseid")] public int CourseId { get; set; }
    [JsonProperty("course")] public string Course { get; set; } = "";
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("lang")] public string Lang { get; set; } = "";
    [JsonProperty("desktop")] public bool Desktop { get; set; }
    [JsonProperty("duedate")] public long DueDate { get; set; }
    [JsonProperty("cansubmit")] public bool CanSubmit { get; set; }
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("lastmodified")] public long LastModified { get; set; }
    [JsonProperty("hastests")] public bool HasTests { get; set; }
    [JsonProperty("testspassed")] public int TestsPassed { get; set; }
    [JsonProperty("teststotal")] public int TestsTotal { get; set; }
    [JsonProperty("grade")] public string Grade { get; set; } = "";
    [JsonProperty("comments")] public int Comments { get; set; }

    /// <summary>The user is a teacher who grades the projects of this assignment.</summary>
    [JsonProperty("cangrade")] public bool CanGrade { get; set; }

    /// <summary>Projects that wait for a grade, for a teacher.</summary>
    [JsonProperty("tograde")] public int ToGrade { get; set; }
}

/// <summary>An assignment with its description, limits and files.</summary>
public sealed class AssignmentDetails : Assignment
{
    [JsonProperty("intro")] public string Intro { get; set; } = "";
    [JsonProperty("maxfiles")] public int MaxFiles { get; set; }
    [JsonProperty("folders")] public bool Folders { get; set; }
    [JsonProperty("drafts")] public bool Drafts { get; set; }
    [JsonProperty("statement")] public string Statement { get; set; } = "";
    [JsonProperty("starter")] public List<ProjectFile> Starter { get; set; } = new();
    [JsonProperty("files")] public List<ProjectFile> Files { get; set; } = new();
}

/// <summary>The answer to a submission.</summary>
public sealed class SubmitResult : Assignment
{
    [JsonProperty("done")] public bool Done { get; set; }
    [JsonProperty("message")] public string Message { get; set; } = "";
}

/// <summary>The result of the tests; the numbers are there only when the teacher shows them.</summary>
public sealed class TestResult
{
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("passed")] public int Passed { get; set; }
    [JsonProperty("total")] public int Total { get; set; }
    [JsonProperty("show")] public bool Show { get; set; }
    [JsonProperty("message")] public string Message { get; set; } = "";
}

/// <summary>A comment of the teacher on a line of the submitted project.</summary>
public sealed class TeacherComment
{
    [JsonProperty("id")] public int Id { get; set; }
    [JsonProperty("filename")] public string FileName { get; set; } = "";

    /// <summary>The line in the submitted file, from 1.</summary>
    [JsonProperty("line")] public int Line { get; set; }
    [JsonProperty("comment")] public string Text { get; set; } = "";
    [JsonProperty("teacher")] public string Teacher { get; set; } = "";
    [JsonProperty("time")] public string Time { get; set; } = "";
}

/// <summary>The saved project of a student in the list of a teacher.</summary>
public sealed class Submission
{
    [JsonProperty("userid")] public int UserId { get; set; }

    /// <summary>The name, or the number of the participant when Moodle hides the names.</summary>
    [JsonProperty("fullname")] public string FullName { get; set; } = "";
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("lastmodified")] public long LastModified { get; set; }
    [JsonProperty("testspassed")] public int TestsPassed { get; set; }
    [JsonProperty("teststotal")] public int TestsTotal { get; set; }
    [JsonProperty("grade")] public string Grade { get; set; } = "";
    [JsonProperty("tograde")] public bool ToGrade { get; set; }
    [JsonProperty("comments")] public int Comments { get; set; }
}

/// <summary>The project of a student with its files and comments, for a teacher.</summary>
public sealed class SubmissionDetails
{
    [JsonProperty("cmid")] public int CmId { get; set; }
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("lang")] public string Lang { get; set; } = "";
    [JsonProperty("desktop")] public bool Desktop { get; set; }
    [JsonProperty("folders")] public bool Folders { get; set; }
    [JsonProperty("maxfiles")] public int MaxFiles { get; set; }
    [JsonProperty("userid")] public int UserId { get; set; }
    [JsonProperty("fullname")] public string FullName { get; set; } = "";
    [JsonProperty("lastmodified")] public long LastModified { get; set; }
    [JsonProperty("files")] public List<ProjectFile> Files { get; set; } = new();
    [JsonProperty("comments")] public List<TeacherComment> Comments { get; set; } = new();
}

/// <summary>Who the token belongs to.</summary>
public sealed class SiteInfo
{
    [JsonProperty("userid")] public int UserId { get; set; }
    [JsonProperty("fullname")] public string FullName { get; set; } = "";
    [JsonProperty("sitename")] public string SiteName { get; set; } = "";
}
