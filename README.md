# CodeLab for Visual Studio

An extension for **Visual Studio 2022 and 2026** that opens, tests and submits the CodeLab assignments of a Moodle site, also
desktop projects in C# (WinForms), which cannot run in a browser.

> Status: **0.4.2, a preview** on the [Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=blagojevicboban.CodeLabForVisualStudio). It needs a version of
> [assignsubmission_codelab](https://github.com/blagojevicboban/moodle-assignsubmission_codelab) newer than 0.12.0, with
> *Visual Studio* turned on by the administrator and *Allow Visual Studio* by the teacher.

## Use

1. **View > Other Windows > CodeLab**, then **Connect to Moodle**. Type the address of the site; the browser opens, sign in there
   as always and allow the access. When the browser cannot reach Visual Studio, the dialog has a way with a code to copy.
2. Choose an assignment and **Open project**. The files go to `CodeLab` in your user folder, with a project that runs with F5:
   C# (console and WinForms), C and C++ get a solution, the other languages open as a folder.
3. **Run Moodle tests**, when the assignment has them, and **Submit to Moodle**. You see the list of files before they are sent.
4. After the teacher grades the project, the comments on its lines are in the **Error List** as messages. **Show comments** brings
   it up; a double click goes to the line.

A student can also begin in Moodle: **Open in Visual Studio** on the page of the assignment. It works for a Windows user after
Visual Studio was started once with this extension. When nobody is connected to that site as the user of the browser, the
window to connect comes first.

### For a teacher

An assignment where you grade shows the students who saved a project, with the state, the grade and the tests. **Open project**
(or a double click) downloads the files of the student and opens them; F5 runs the program. What you change there stays on your
computer.

- A right click on a line of the code, **CodeLab: Comment on this line...**, writes a comment that is saved in Moodle on that line
  of the file the student sent. The student reads it after the grade is released, in Moodle and in the Error List.
- The comments that are there already are in the Error List; a right click on their line can delete them.
- When the student saves the project again, **Open project** downloads the new one and keeps your copy in the folder beside.
- **Open in Moodle** goes to the grade of the chosen student. The grade is given there. Projects of groups are only in Moodle.

The program of a student runs with your rights, as any other program: look at the code before you run it or open its form in the
designer.

Visual Studio has no Serbian, but this window has: choose the language at the bottom. *Automatic* takes Serbian when the regional
format of Windows is Serbian.

Moodle never replaces a newer submission without a question, and **Download again** keeps a copy of your files in the folder
beside.

## Classroom

Close Visual Studio and run on every computer, as the Windows user of the students:

```
powershell -ExecutionPolicy Bypass -File install.ps1 -Vsix \\server\share\CodeLab.VS.vsix
```

The script is [tools/install.ps1](tools/install.ps1). It installs into every Visual Studio 2022 and 2026 on the computer, for
the Windows user who runs it.

## Security

- The password is typed only in the browser. The extension gets a one-time code (OAuth loopback, PKCE) and exchanges it for a
  token that works only for the CodeLab assignments of that user, for 30 days.
- The token stays in memory. With *Keep me connected* it is also saved, encrypted for the Windows user (DPAPI). Do not use that
  on a computer where students share a Windows account.
- Only HTTPS, except for `localhost`. Redirects are not followed, so the token goes to no other address.
- The link of the button (`codelab-vs://`) has the address of the site, the number of the assignment and the number of the user,
  and no token. Any page can have such a link, so it only opens assignments of an account that the user connected. Windows
  gives it to `CodeLab.Open.exe`, which hands it over through a pipe that only programs of the same Windows user can write to.
- Project files of MSBuild and NuGet that come from Moodle are never written to the disk: the extension makes its own. A teacher
  also does not get files such as `package.json` from a student, since Visual Studio can install packages as soon as it sees them.
- The projects a teacher opens stay in `CodeLab` in the user folder of the teacher until they are deleted there.

## Build

Visual Studio 2026 with the workload *Visual Studio extension development*, or its build tools.

```
msbuild src\CodeLab.VS\CodeLab.VS.csproj -restore -p:Configuration=Release
dotnet test tests\CodeLab.Core.Tests
```

`src/CodeLab.Core` has everything that needs no Visual Studio (the web services, sign-in, project files) and is covered by the
tests; `src/CodeLab.VS` is the window and the package.

To install into the experimental instance use `tools/install.ps1 -Vsix ... -RootSuffix Exp`. `VSIXInstaller /quiet` alone is not
enough: without `devenv.com /updateConfiguration`, which the script runs, Visual Studio looks for the extension in its old folder
and the window stays empty.

## License

GNU GPL v3 or later.
