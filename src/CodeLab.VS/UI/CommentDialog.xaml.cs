// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System.Windows;
using System.Windows.Controls;
using CodeLab.Core;
using Microsoft.VisualStudio.PlatformUI;

namespace CodeLab.VS.UI;

/// <summary>Asks a teacher for the text of a comment on a line.</summary>
public partial class CommentDialog : DialogWindow
{
    public CommentDialog(string student, string file, int line, string code)
    {
        InitializeComponent();
        Title = student;
        Where.Text = Strings.Get("CommentWhere", file, line);
        Code.Text = code;
        Code.Visibility = code.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Problem.Visibility = Visibility.Collapsed;
        Loaded += (_, _) => Input.Focus();
    }

    /// <summary>The same question again, with what the user wrote and why it was not saved.</summary>
    public CommentDialog(CommentDialog before, string problem) : this(before.Title, "", 0, before.Code.Text)
    {
        Where.Text = before.Where.Text;
        Input.Text = before.Input.Text;
        Problem.Text = problem;
        Problem.Visibility = Visibility.Visible;
    }

    public string Comment => Input.Text.Trim();

    private void OnChanged(object sender, TextChangedEventArgs e) => SaveButton.IsEnabled = Comment.Length > 0;

    private void OnSave(object sender, RoutedEventArgs e) => DialogResult = true;
}
