// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using CodeLab.Core;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace CodeLab.VS.UI;

/// <summary>
/// The accounts, the assignments of the chosen one, and what can be done with an assignment: a student works on it, a teacher
/// opens the projects of the students.
/// </summary>
public partial class AssignmentsControl : UserControl
{
    private readonly AccountStore store;

    private readonly TeacherComments comments;

    // Once is enough for a teacher who opens thirty projects in a row.
    private static bool warned;

    private bool busy;

    // The link that is being opened reads the list itself.
    private bool opening;

    // The number of the last link: an older one that still waits is given up.
    private int links;

    // The student chosen last, to stay chosen after a refresh.
    private int student;

    // The answers of the site that arrive after the user chose something else are not shown.
    private int request;

    /// <param name="store">The connected users.</param>
    /// <param name="comments">The comments in the Error List.</param>
    /// <param name="language">The language that is chosen, see Language.</param>
    /// <param name="choose">What to do when the user chooses another one.</param>
    public AssignmentsControl(AccountStore store, TeacherComments comments, string language, Action<string> choose)
    {
        this.store = store;
        this.comments = comments;
        InitializeComponent();
        foreach (var choice in Core.Language.Choices)
        {
            var name = choice switch { "en" => "English", "sr-Latn" => "Srpski", "sr-Cyrl" => "Српски", _ => Strings.Get("LanguageAuto") };
            Languages.Items.Add(new ComboBoxItem { Content = name, Tag = choice, IsSelected = choice == language });
        }
        Languages.SelectionChanged += (_, _) => choose((string)((ComboBoxItem)Languages.SelectedItem).Tag);
        ShowAccounts(store.Accounts.FirstOrDefault());
    }

    private Account? Current => (Accounts.SelectedItem as ComboBoxItem)?.Tag as Account;

    private Assignment? Selected => (List.SelectedItem as AssignmentItem)?.Assignment;

    private Submission? Student => (Students.SelectedItem as SubmissionItem)?.Submission;

    private static MoodleClient Client(Account account) => new(account.Site, account.Token);

    private void ShowAccounts(Account? chosen)
    {
        Accounts.Items.Clear();
        foreach (var account in store.Accounts)
        {
            Accounts.Items.Add(new ComboBoxItem { Content = $"{account.FullName} - {new Uri(account.Site).Host}", Tag = account });
        }
        Accounts.Visibility = store.Accounts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Accounts.SelectedIndex = chosen == null ? -1 : store.Accounts.ToList().IndexOf(chosen);
        if (chosen == null)
        {
            ShowList(Array.Empty<Assignment>(), null);
            Status.Text = Strings.Get("NotConnected");
        }
        ShowButtons();
    }

    private void ShowButtons()
    {
        ConnectButton.IsEnabled = !busy;
        Accounts.IsEnabled = !busy;
        Languages.IsEnabled = !busy;
        // Not IsEnabled: a list that is off is light grey in the dark theme.
        List.IsHitTestVisible = !busy;
        RefreshButton.IsEnabled = DisconnectButton.IsEnabled = !busy && Current != null;
        var assignment = Selected;
        var here = assignment != null && Current != null && ProjectScaffolder.Find(ProjectScaffolder.DefaultRoot, Current, assignment) != null;
        Details.Visibility = assignment == null ? Visibility.Collapsed : Visibility.Visible;
        var grades = assignment?.CanGrade == true;
        IntroPane.Visibility = grades ? Visibility.Collapsed : Visibility.Visible;
        Students.Visibility = OnlyToGrade.Visibility = grades ? Visibility.Visible : Visibility.Collapsed;
        Students.IsHitTestVisible = !busy;
        OpenButton.IsEnabled = !busy && (!grades || Student != null);
        SubmitButton.Visibility = grades ? Visibility.Collapsed : Visibility.Visible;
        LatestButton.Visibility = here && !grades ? Visibility.Visible : Visibility.Collapsed;
        LatestButton.IsEnabled = !busy;
        TestsButton.Visibility = assignment?.HasTests == true && !grades ? Visibility.Visible : Visibility.Collapsed;
        TestsButton.IsEnabled = !busy && here;
        CommentsButton.Visibility = assignment?.Comments > 0 && !grades ? Visibility.Visible : Visibility.Collapsed;
        CommentsButton.IsEnabled = !busy;
        SubmitButton.IsEnabled = !busy && here && assignment?.CanSubmit == true;
    }

    private void ShowList(IEnumerable<Assignment> assignments, int? selected)
    {
        var items = assignments.Select(a => new AssignmentItem(a)).ToList();
        var view = new ListCollectionView(items);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AssignmentItem.Course)));
        view.SortDescriptions.Add(new SortDescription(nameof(AssignmentItem.Course), ListSortDirection.Ascending));
        view.Filter = item => Search.Text.Trim().Length == 0 || ((AssignmentItem)item).Matches(Search.Text.Trim());
        List.ItemsSource = view;
        List.SelectedItem = items.FirstOrDefault(i => i.Assignment.CmId == selected);
        ShowButtons();
    }

    /// <summary>Do one thing at a time, with the buttons off, and say what went wrong.</summary>
    private void Run(Func<Task> action) => ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (busy)
        {
            return;
        }
        busy = true;
        Status.Text = Strings.Get("Working");
        ShowButtons();
        try
        {
            await action();
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (Status.Text == Strings.Get("Working"))
            {
                Status.Text = "";
            }
        }
        catch (Exception e) when (!ErrorHandler.IsCriticalException(e))
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            Status.Text = e.Message;
            if (e is not CodeLabException)
            {
                ActivityLog.TryLogError("CodeLab", e.ToString());
            }
        }
        finally
        {
            busy = false;
            ShowButtons();
        }
    }).FileAndForget("codelab/action");

    private async Task RefreshAsync(int? selected)
    {
        var account = Current;
        if (account == null)
        {
            return;
        }
        var assignments = await Client(account).ListAssignmentsAsync();
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        ShowList(assignments, selected);
        await comments.LoadAsync();
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (assignments.Count == 0)
        {
            Status.Text = Strings.Get("NoAssignments");
        }
    }

    private void OnAccountChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Current != null && !opening)
        {
            ShowList(Array.Empty<Assignment>(), null);
            Run(() => RefreshAsync(null));
        }
    }

    private void OnConnect(object sender, RoutedEventArgs e)
    {
        var dialog = new ConnectDialog(Current?.Site ?? "");
        if (dialog.ShowModal() == true && dialog.Account != null)
        {
            store.Add(dialog.Account);
            ShowAccounts(dialog.Account);
        }
    }

    /// <summary>Open what a link of the browser names, for the user who was signed in there.</summary>
    public void Open(string text) => ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var mine = ++links;
        // Something else is being done, or a question waits for an answer.
        while (busy || ComponentDispatcher.IsThreadModal)
        {
            await Task.Delay(300);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (mine != links)
            {
                return;
            }
        }
        OpenLink link;
        try
        {
            link = OpenLink.Parse(text);
        }
        catch (CodeLabException e)
        {
            Status.Text = e.Message;
            return;
        }
        var account = store.Accounts.FirstOrDefault(link.IsOf);
        if (account == null)
        {
            var dialog = new ConnectDialog(link.Site, Strings.Get("LinkConnect", new Uri(link.Site).Host));
            if (dialog.ShowModal() != true || dialog.Account == null)
            {
                return;
            }
            account = dialog.Account;
            store.Add(account);
        }
        opening = true;
        try
        {
            ShowAccounts(account);
        }
        finally
        {
            opening = false;
        }
        Run(async () =>
        {
            if (link.StudentId > 0)
            {
                // The list of students selects this one, also when the project has a grade already.
                student = link.StudentId;
                OnlyToGrade.IsChecked = false;
            }
            await RefreshAsync(link.CmId);
            if (!link.IsOf(account))
            {
                throw new CodeLabException(Strings.Get("LinkOtherUser", account.FullName));
            }
            var assignment = Selected ?? throw new CodeLabException(Strings.Get("LinkNotListed"));
            List.ScrollIntoView(List.SelectedItem);
            if (link.StudentId > 0)
            {
                if (!assignment.CanGrade)
                {
                    throw new CodeLabException(Strings.Get("LinkNotListed"));
                }
                await OpenStudentAsync(account, assignment, new Submission { UserId = link.StudentId });
            }
            else if (!assignment.CanGrade)
            {
                await OpenMineAsync(account, assignment, false);
            }
        });
    }).FileAndForget("codelab/link");

    private void OnDisconnect(object sender, RoutedEventArgs e)
    {
        if (Current != null)
        {
            store.Remove(Current);
            ShowAccounts(store.Accounts.FirstOrDefault());
        }
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => Run(() => RefreshAsync(Selected?.CmId));

    private void OnSearch(object sender, TextChangedEventArgs e) => (List.ItemsSource as ICollectionView)?.Refresh();

    private void OnSelected(object sender, SelectionChangedEventArgs e)
    {
        ShowButtons();
        Intro.Text = "";
        var mine = ++request;
        Students.ItemsSource = null;
        if (Current is { } teacher && Selected is { CanGrade: true } graded)
        {
            ThreadHelper.JoinableTaskFactory.RunAsync(() => ShowStudentsAsync(teacher, graded, mine)).FileAndForget("codelab/students");
        }
        else if (Current is { } account && Selected is { } assignment)
        {
            ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                string text;
                try
                {
                    text = PlainText.FromHtml((await Client(account).GetAssignmentAsync(assignment.CmId)).Intro);
                }
                catch (CodeLabException problem)
                {
                    text = problem.Message;
                }
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                if (mine == request)
                {
                    Intro.Text = text;
                }
            }).FileAndForget("codelab/intro");
        }
    }

    private async Task ShowStudentsAsync(Account account, Assignment assignment, int mine)
    {
        var problem = "";
        IReadOnlyList<Submission> submissions = Array.Empty<Submission>();
        try
        {
            submissions = await Client(account).ListSubmissionsAsync(assignment.CmId);
        }
        catch (CodeLabException e)
        {
            problem = e.Message;
        }
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (mine != request)
        {
            return;
        }
        var items = submissions.Select(s => new SubmissionItem(s)).ToList();
        Students.ItemsSource = new ListCollectionView(items)
        {
            Filter = item => OnlyToGrade.IsChecked != true || ((SubmissionItem)item).Submission.ToGrade,
        };
        Students.SelectedItem = items.FirstOrDefault(i => i.Submission.UserId == student);
        if (problem.Length > 0 || items.Count == 0)
        {
            Status.Text = problem.Length > 0 ? problem : Strings.Get("NoSubmissions");
        }
        ShowButtons();
    }

    private void OnStudentSelected(object sender, SelectionChangedEventArgs e)
    {
        student = Student?.UserId ?? student;
        ShowButtons();
    }

    private void OnOnlyToGrade(object sender, RoutedEventArgs e) => (Students.ItemsSource as ICollectionView)?.Refresh();

    private void OnDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (Selected != null && (e.OriginalSource as FrameworkElement)?.DataContext is AssignmentItem or SubmissionItem)
        {
            Open(false);
        }
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Open(false);
    }

    private void OnOpenLatest(object sender, RoutedEventArgs e)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Open(true);
    }

    /// <summary>Open the project of an assignment: the one on this computer, or the files from Moodle.</summary>
    private void Open(bool again)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (Current is not { } account || Selected is not { } assignment)
        {
            return;
        }
        if (assignment.CanGrade)
        {
            if (Student is { } chosen)
            {
                Run(() => OpenStudentAsync(account, assignment, chosen));
            }
            return;
        }
        Run(() => OpenMineAsync(account, assignment, again));
    }

    private async Task OpenMineAsync(Account account, Assignment assignment, bool again)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var folder = ProjectScaffolder.Find(ProjectScaffolder.DefaultRoot, account, assignment);
        if (folder != null && !again)
        {
            StudioProjects.Open(ProjectScaffolder.Existing(folder), MainFile(folder));
            return;
        }
        if (folder != null && !Ask(Strings.Get("OpenLatestAsk")))
        {
            return;
        }
        var details = await Client(account).GetAssignmentAsync(assignment.CmId);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var backup = "";
        if (folder != null)
        {
            StudioProjects.SaveAll();
            StudioProjects.CloseIfIn(folder);
            backup = ProjectScaffolder.BackUp(folder, DateTime.Now);
        }
        else
        {
            details.Course = assignment.Course;
            folder = ProjectScaffolder.FolderFor(ProjectScaffolder.DefaultRoot, account, details);
        }
        var path = ProjectScaffolder.Write(folder, account, details, DotNetSdk.FrameworkFor(StudioProjects.Major));
        StudioProjects.Open(path, MainFile(folder));
        Status.Text = backup.Length > 0 ? Strings.Get("OpenLatestDone", backup) : "";
    }

    /// <summary>
    /// Open the project of a student. What the teacher changed in it stays until the student saves a new one, and then it is in a
    /// folder beside.
    /// </summary>
    private async Task OpenStudentAsync(Account account, Assignment assignment, Submission chosen)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (!warned && !Ask(Strings.Get("OpenStudentAsk")))
        {
            return;
        }
        warned = true;
        var submission = await Client(account).GetSubmissionAsync(assignment.CmId, chosen.UserId);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var folder = ProjectScaffolder.FindSubmission(ProjectScaffolder.DefaultRoot, account, assignment.CmId, chosen.UserId);
        var backup = "";
        if (folder != null)
        {
            if (ProjectManifest.Read(folder)?.LastModified == submission.LastModified)
            {
                StudioProjects.Open(ProjectScaffolder.Existing(folder), MainFile(folder));
                return;
            }
            StudioProjects.SaveAll();
            StudioProjects.CloseIfIn(folder);
            backup = ProjectScaffolder.BackUp(folder, DateTime.Now);
        }
        folder ??= ProjectScaffolder.FolderForSubmission(ProjectScaffolder.DefaultRoot, account, submission);
        var path = ProjectScaffolder.WriteSubmission(folder, account, submission, DotNetSdk.FrameworkFor(StudioProjects.Major));
        StudioProjects.Open(path, MainFile(folder));
        Status.Text = backup.Length > 0 ? Strings.Get("StudentAgain", backup) : "";
    }

    /// <summary>The comments are for the project that is open, so open the one of this assignment first.</summary>
    private void OnComments(object sender, RoutedEventArgs e)
    {
        if (Current is not { } account || Selected is not { } assignment)
        {
            return;
        }
        Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            var folder = ProjectScaffolder.Find(ProjectScaffolder.DefaultRoot, account, assignment)
                ?? throw new CodeLabException(Strings.Get("NotDownloaded"));
            if (!string.Equals(folder, StudioProjects.OpenedFolder(), StringComparison.OrdinalIgnoreCase))
            {
                StudioProjects.Open(ProjectScaffolder.Existing(folder), MainFile(folder));
            }
            await comments.LoadAsync();
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            comments.Show();
        });
    }

    private static string MainFile(string folder) => Path.Combine(folder, ProjectManifest.Read(folder)?.MainFile ?? "");

    /// <summary>The project of the chosen assignment as it is on the disk, after everything is saved.</summary>
    private static (string Folder, ProjectManifest Manifest, CollectedProject Project) Collect(Account account, Assignment assignment)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var folder = ProjectScaffolder.Find(ProjectScaffolder.DefaultRoot, account, assignment)
            ?? throw new CodeLabException(Strings.Get("NotDownloaded"));
        StudioProjects.SaveAll();
        var manifest = ProjectManifest.Read(folder)!;
        return (folder, manifest, ProjectCollector.Collect(folder, manifest));
    }

    private void OnRunTests(object sender, RoutedEventArgs e)
    {
        if (Current is not { } account || Selected is not { } assignment)
        {
            return;
        }
        Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            var (folder, manifest, project) = Collect(account, assignment);
            if (project.Errors.Count > 0)
            {
                throw new CodeLabException(string.Join(Environment.NewLine, project.Errors));
            }
            var result = await Client(account).RunTestsAsync(assignment.CmId, project.Files);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (result.Status == "done")
            {
                manifest.Tested = project.Fingerprint;
                manifest.Write(folder);
            }
            var text = result.Status switch
            {
                "done" when result.Show => Strings.Get("TestsResult", result.Passed, result.Total) + " " + result.Message,
                "done" => Strings.Get("TestsDone"),
                "notests" => Strings.Get("TestsNone"),
                _ => result.Message.Length > 0 ? result.Message : Strings.Get("TestsBusy"),
            };
            Status.Text = text.Trim();
        });
    }

    private void OnSubmit(object sender, RoutedEventArgs e)
    {
        if (Current is not { } account || Selected is not { } assignment)
        {
            return;
        }
        Run(async () =>
        {
            try
            {
                await SubmitAsync(account, assignment);
            }
            catch (Exception problem) when (!ErrorHandler.IsCriticalException(problem))
            {
                // The line at the bottom is easy to miss, and the student would think that the project is submitted.
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                VsShellUtilities.ShowMessageBox(ServiceProvider.GlobalProvider, problem.Message, Strings.Get("NotSubmitted"),
                    OLEMSGICON.OLEMSGICON_WARNING, OLEMSGBUTTON.OLEMSGBUTTON_OK, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
                throw;
            }
        });
    }

    private async Task SubmitAsync(Account account, Assignment assignment)
    {
        var client = Client(account);
        // The dates and the statement can have changed since the list was read.
        var details = await client.GetAssignmentAsync(assignment.CmId);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (!details.CanSubmit)
        {
            throw new CodeLabException(Strings.Get("NotHere"));
        }
        var (folder, manifest, project) = Collect(account, assignment);
        manifest.MaxFiles = details.MaxFiles;
        var dialog = new SubmitDialog(details, project, manifest.Tested == project.Fingerprint);
        if (dialog.ShowModal() != true)
        {
            return;
        }
        var from = manifest.LastModified;
        if (details.LastModified > from)
        {
            if (!Ask(Strings.Get("Overwrite")))
            {
                return;
            }
            from = details.LastModified;
        }
        var result = await client.SubmitAsync(assignment.CmId, project.Files, from, dialog.Final, dialog.Accepted);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (!result.Done)
        {
            throw new CodeLabException(result.Message);
        }
        manifest.LastModified = result.LastModified;
        manifest.MainFile = project.Files[0].Name;
        manifest.Write(folder);
        await RefreshAsync(assignment.CmId);
        Status.Text = Strings.Get(result.Status == "draft" ? "SavedDraft" : "SubmittedDone");
    }

    private void OnOpenInMoodle(object sender, RoutedEventArgs e)
    {
        if (Current is { } account && Selected is { } assignment)
        {
            var student = assignment.CanGrade && Student != null ? $"&action=grader&userid={Student.UserId}" : "";
            Process.Start(new ProcessStartInfo($"{account.Site}/mod/assign/view.php?id={assignment.CmId}{student}") { UseShellExecute = true });
        }
    }

    private static bool Ask(string question)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return VsShellUtilities.ShowMessageBox(ServiceProvider.GlobalProvider, question, "CodeLab", OLEMSGICON.OLEMSGICON_QUERY,
            OLEMSGBUTTON.OLEMSGBUTTON_YESNO, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_SECOND) == (int)VSConstants.MessageBoxResult.IDYES;
    }
}
