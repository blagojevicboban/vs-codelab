# CodeLab for Visual Studio

An extension for **Visual Studio 2022 and 2026** that opens, tests and submits the CodeLab assignments of a Moodle site, also
desktop projects in C# (WinForms), which cannot run in a browser.

> Status: **0.2.0, in development**. Not on the Visual Studio Marketplace yet. It needs a version of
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
- Project files of MSBuild and NuGet that come from Moodle are never written to the disk: the extension makes its own.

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
