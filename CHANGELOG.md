# Changelog

## 0.5.0 (2027-01-01, preview on the Visual Studio Marketplace)

- The button **Open in Visual Studio** beside a submitted project in Moodle opens the project of that student for the teacher.
  The site needs a version of assignsubmission_codelab that has the button.

## 0.4.2 (2027-01-01, preview on the Visual Studio Marketplace)

- A C# project that is opened here no longer shows the message IDE1006 (naming rule) for names like `btnAdd_Click`, which the
  designer makes. A project that is on this computer already keeps its settings until **Download again**.

## 0.4.1 (2026-12-31, preview on the Visual Studio Marketplace)

- The button **Open in Visual Studio** on the page of an assignment in Moodle opens the project here, and starts Visual Studio when
  it does not run. A project that is on this computer already is not replaced. The site needs a version of
  assignsubmission_codelab that has the button.
- When Moodle does not take a project, a message says so; until now it was only a line at the bottom of the window.
- Before a project is submitted, a note says when the Moodle tests have not been run on this version of the code.

## 0.3.1 (2026-12-31, preview on the Visual Studio Marketplace)

- **Open project** works when another solution is open. Until now that solution stayed open, and only the main program was shown
  in the editor.

## 0.3.0 (2026-12-30, preview on the Visual Studio Marketplace)

- For a teacher: the list of the saved projects of the students, with a filter for those that wait for a grade; a project opens
  with one click and runs with F5.
- Comments on the lines of the project of a student from the menu of the code, also when the teacher changed the code here.
- A project keeps its name in the folder after the assignment gets another one in Moodle.
- Another language is shown at once; until now the window kept the old texts until Visual Studio was started again.
- The description and the screenshots for the Visual Studio Marketplace are in `marketplace`.

## 0.2.0 (in development)

- The comments of the teacher are in the Error List when the project is open; a double click goes to the line, also after the
  code was changed. **Show comments** opens the project and the list.
- The window in English and Serbian (Latin and Cyrillic), with a choice of the language.
- `tools/install.ps1` installs the extension on the computers of a classroom without questions.

## 0.1.0 (in development)

- Connect to a Moodle site through the browser, also with a code to copy; more than one site or user.
- The list of assignments with language, state, tests, grade and due date.
- Open an assignment as a C# (console, WinForms), C or C++ project, or as a folder in the other languages.
- Run the tests of the assignment and submit the project, with drafts and the submission statement.
