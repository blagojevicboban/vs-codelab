# CodeLab for Moodle

Open, test and submit the programming assignments of your Moodle course without leaving Visual Studio. Teachers open the
projects of their students the same way and write comments on the lines of the code.

It is made for desktop projects too: C# with Windows Forms, which cannot run in a browser, opens with its designer and runs
with F5.

![A Windows Forms assignment in the designer, with the list of assignments beside it](images/designer.png)

> **Your Moodle site needs the plugin [CodeLab assignment submission](https://github.com/blagojevicboban/moodle-assignsubmission_codelab),
> a version newer than 0.12.0.** The administrator and the teacher have to allow Visual Studio in it, see *Requirements*.
> Without that this extension has nothing to show.
>
> **That version of the plugin is not released yet.** Until it is out, this preview is here to look at and to plan with.

## For students

- **Your assignments in one window**, with the language, the state, the grade and the due date.
- **One click from Moodle.** The button *Open in Visual Studio* on the page of the assignment opens the project here, and starts
  Visual Studio when it does not run. Start Visual Studio once after you install the extension.
- **A project that is ready to run.** C#, C and C++ assignments open as a solution; the other languages open as a folder.
- **The tests of the assignment** run on your files before you submit, when the teacher has added them.
- **Submit from Visual Studio.** You see the list of files before they are sent, and a newer submission in Moodle is never
  replaced without a question.
- **The comments of the teacher are in the Error List.** A double click goes to the line, also after you changed the code.

![The comments of the teacher in the Error List](images/comments.png)

![Tests of an assignment in C](images/tests.png)

![The files that will be sent, and the submission statement](images/submit.png)

## For teachers

- **The projects of the students** are in a list with the state, the grade and the tests. One filter leaves only those that
  wait for a grade.
- **One click from Moodle.** The button *Open in Visual Studio* beside a submitted project on the grading page opens the
  project of that student here.
- **Open a project and press F5.** What you change stays on your computer.
- **Comment on a line** with a right click in the code. The comment is saved in Moodle, and the student reads it after the
  grade is released.
- **Open in Moodle** goes to the grading page of the chosen student. The grade itself is given there.

![The projects of the students and a comment on a line](images/teacher.png)

![Writing a comment for the student](images/comment.png)

The program of a student runs with your rights, as any other program: look at the code before you run it or open its form.

## Get started

1. Open **View > Other Windows > CodeLab** and choose **Connect to Moodle**.
2. Type the address of your site. The browser opens; sign in there as always and allow the access.
3. Choose an assignment and **Open project**.

The window is in English and Serbian (Latin and Cyrillic). Choose the language at its bottom.

## Requirements

- Visual Studio 2022 or 2026 on a 64-bit Intel or AMD computer. It was tried in Visual Studio 2026.
- The workload *.NET desktop development* for C#, or *Desktop development with C++* for C and C++.
- Moodle 4.5 to 5.3 with the plugin *CodeLab assignment submission*, a version newer than 0.12.0:
  - the administrator turns on **Visual Studio** in the settings of the plugin, and web services with the REST protocol. The
    settings page says what is still missing;
  - the teacher turns on **Allow Visual Studio** in the assignment.

Projects that a group submits together can be graded only in Moodle.

## Privacy and security

- You type your password only in the browser. The extension gets a token that works only for the CodeLab assignments of your
  account, for 30 days. The token of a site administrator reaches the assignments of all courses, so connect such an account
  only on your own computer.
- The token is saved only when you choose *Keep me connected*, encrypted for your Windows user. Do not use that where students
  share a Windows account.
- The extension talks only to the Moodle site you typed, over HTTPS. When you run the tests, the site sends your files to the
  CodeLab server that its administrator chose.

## Free and open source

The extension is free, under the GNU GPL v3 or later. The code is on
[GitHub](https://github.com/blagojevicboban/vs-codelab). This is a preview: please
[report what does not work](https://github.com/blagojevicboban/vs-codelab/issues).

More about CodeLab: [codelabedu.com](https://codelabedu.com/)
