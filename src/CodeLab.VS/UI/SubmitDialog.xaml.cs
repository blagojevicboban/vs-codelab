// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Linq;
using System.Text;
using System.Windows;
using CodeLab.Core;
using Microsoft.VisualStudio.PlatformUI;

namespace CodeLab.VS.UI;

/// <summary>Shows what is sent to Moodle, and asks for the statement and the final submission.</summary>
public partial class SubmitDialog : DialogWindow
{
    private readonly AssignmentDetails assignment;

    private readonly bool good;

    /// <param name="tested">Whether the tests of the assignment ran on these files.</param>
    public SubmitDialog(AssignmentDetails assignment, CollectedProject project, bool tested)
    {
        this.assignment = assignment;
        good = project.Errors.Count == 0;
        InitializeComponent();
        AssignmentName.Text = assignment.Name;
        Errors.Text = string.Join(Environment.NewLine, project.Errors);
        Errors.Visibility = good ? Visibility.Collapsed : Visibility.Visible;
        Files.Text = string.Join(Environment.NewLine,
            project.Files.Select(f => $"{f.Name} ({Math.Max(1, Encoding.UTF8.GetByteCount(f.Text) / 1024)} KB)"));
        Skipped.Text = string.Join(Environment.NewLine, project.Skipped);
        Skipped.Visibility = SkippedLabel.Visibility = project.Skipped.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NotTested.Visibility = good && assignment.HasTests && !tested ? Visibility.Visible : Visibility.Collapsed;
        FinalBox.Visibility = assignment.Drafts ? Visibility.Visible : Visibility.Collapsed;
        Statement.Text = assignment.Statement;
        ShowChoice();
    }

    /// <summary>The draft is submitted for grading.</summary>
    public bool Final => assignment.Drafts && FinalBox.IsChecked == true;

    public bool Accepted => NeedsStatement && AcceptBox.IsChecked == true;

    /// <summary>The statement is asked for when the files go for grading, not for a draft.</summary>
    private bool NeedsStatement => assignment.Statement.Length > 0 && (!assignment.Drafts || Final);

    private void ShowChoice()
    {
        Statement.Visibility = AcceptBox.Visibility = NeedsStatement ? Visibility.Visible : Visibility.Collapsed;
        SubmitButton.IsEnabled = good && (!NeedsStatement || Accepted);
    }

    private void OnChoice(object sender, RoutedEventArgs e) => ShowChoice();

    private void OnSubmit(object sender, RoutedEventArgs e) => DialogResult = true;
}
