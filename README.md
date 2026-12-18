<div align="center">
  <img src="docs/banner.png" alt="مسار ألماني — Masar German, desktop" width="100%">

  <h3>مسار ألماني · Masar German for Windows</h3>

  <p><em>The German course for Arabic speakers, from the alphabet to a B1 mock exam, as an offline .NET desktop app.</em></p>

  <p>
    <img src="https://img.shields.io/badge/version-1.0.2-127A5B" alt="version 1.0.2">
    <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet" alt=".NET 8">
    <img src="https://img.shields.io/badge/Avalonia-11.3-8B44AC" alt="Avalonia 11.3">
    <img src="https://img.shields.io/badge/platform-Windows%20x64-0078D4?logo=windows" alt="Windows x64">
    <img src="https://img.shields.io/github/last-commit/YoussifMedhate/masar-german-desktop" alt="last commit">
    <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-127A5B" alt="MIT license"></a>
  </p>
</div>

## Contents

| Start here | The build | The detail |
| --- | --- | --- |
| [What this is](#what-this-is) | [Tech stack and architecture](#tech-stack-and-architecture) | [Content format](#content-format) |
| [Who it is for](#who-it-is-for) | [Build and run](#build-and-run) | [Progress format](#progress-format) |
| [Features](#features) | [Project structure](#project-structure) | [Version and changelog](#version-and-changelog) |
| [Screenshots](#screenshots) | [Troubleshooting](#troubleshooting) | [Author](#author) |

---

## What this is

Masar German is an offline-first Windows app that teaches German from zero to
B1 to someone who reads Arabic. It is the desktop build of the Android app
([masar-german](https://github.com/YoussifMedhate/masar-german)): the same three
level files, the same words, the same FSRS-5 scheduler, and the same progress
file, so a learner can move between the phone and the desktop without losing
anything.

Each level ships as one JSON file of lessons. A lesson shows the matching pages
of your printed book once you point the app at that PDF, opens the lesson's
videos on YouTube, explains the grammar in Egyptian Arabic, and ends with a
recall check. Words you answer correctly enter a spaced-repetition schedule
that decides when each one comes back. Around that spine sit graded reading and
listening texts, grammar practice, a CEFR progress passport, a timed mock exam,
and a backup screen that keeps your progress in one file.

## Who it is for

You are starting German from nothing and reading Arabic, working through
A1 → B1 on a Windows machine, often without a reliable connection. The interface
is Arabic and right-to-left; German always appears in its own left-to-right run
so mixed lines stay readable. Nothing in the app needs an account, and nothing
leaves your machine unless you send it out yourself.

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Features

### Lessons and levels

- Three levels, each loaded from its own file: **A1** 42 lessons / 102 videos /
  509 words, **A2** 43 / 60 / 515, **B1** 52 / 78 / 520.
- A lesson shows the page range of your printed book for that lesson, the
  lesson's videos with their real titles and durations, Arabic grammar notes,
  and a private notes box.
- The pages themselves are rendered from your own PDF, chosen once per level,
  page by page, inside the lesson.
- Long lessons are split into sittings of about 25 minutes, each with its own
  done mark.
- A recall check of up to 8 questions closes the lesson. Only the words it asked
  and you answered correctly enter the review schedule; the rest stay new.
- A daily plan puts the next lesson and the due reviews in one place.

### Word review

- FSRS-5 scheduling with the published default weights (ts-fsrs 4.7.0). A card
  is one headword plus one meaning, so a word repeated across lessons is a
  single card, while a homograph stays two.
- The review tab lists what is due, runs a session, and explains the schedule
  rather than hiding it.
- New cards per day (default 15) and a session cap (default 60) are adjustable
  and persist.
- Weak words, ranked by the mistakes you actually made, and favourites.

### Grammar practice

- One card per rule, scheduled from your answers on that rule's exercises.
- The card says why it is due: when you last answered it, how it went, and when
  it is next due. A rule you have never practised reads «لسه ما اتقاسش» instead of
  showing an invented date.

### CEFR progress passport

- 19 units across the three levels, each with its can-do statements.
- Every figure comes from a measurement the app took: a saved unit checkpoint,
  your review accuracy, or a mock exam. A can-do with no evidence prints
  «لسه ما اتقاسش» rather than a zero.

### Reading and listening

- Nine graded texts, three per level, each with comprehension questions and a
  60% pass mark.
- Listening texts are read aloud with the machine's own German text-to-speech.

### Your own words, search and export

- Add a word from outside the lessons; it is scheduled like any other word.
- Search by Arabic meaning or by German, with the normalisation a learner
  actually types: with or without diacritics, أ/إ/آ for ا, ى for ي, ة for ه, and
  German ä/ö/ü/ß typed as ae/oe/ue/ss.
- Export every word as a tab-separated file Anki imports, and the whole progress
  as JSON.

### Practice extras

- A shadowing list of sentences with their Arabic next to them, read aloud for
  repetition.
- Minimal-pair ear training: eight word pairs that differ by one sound, each
  with the difference explained in Arabic.
- Production practice per lesson: type the German, pick the article, write the
  plural, fill the gap, order the sentence, take dictation.

### Exams

- A quick twelve-question level check.
- A timed mock exam per level with the official Goethe section lengths. Reading,
  writing and listening are scored at the 60% pass mark; speaking is practice
  with no score, because there is no assessor on the machine.
- A placement test that suggests a starting lesson without marking anything done.
- Error diagnosis from the mistake log: the weakest lessons and the grammar
  patterns behind the misses.

### Progress, XP and stats

- XP comes only from work: 2 per correct answer, 10 for finishing a lesson, 10
  for passing a graded text, 25 for saving a checkpoint or a mock exam. Opening
  the app pays nothing, a wrong answer never takes XP away.
- A day counts toward the streak only when a lesson was finished or a question
  answered.
- The stats page prints what was measured and nothing else.

### Backup and the desktop stand-ins

- One backup file holds your progress plus the date, the app version, the counts
  and a checksum. It goes wherever you save it, and the app keeps the last five
  copies beside your progress.
- Every restore writes a copy of the current state first, so a wrong pick is
  undoable. A file that was edited or cut short is refused instead of
  half-applied.
- The phone's share sheet becomes a Save dialog plus "show in folder" and
  copy-to-clipboard; the phone's daily reminder becomes a Windows Task Scheduler
  entry that starts the app at the time you set.

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Screenshots

Real screens, rendered from the app itself by the screenshot tool in
`tools/Masar.Shots` (Avalonia headless, Skia drawing), not mockups. They carry a
sample progress so the screens are not empty.

| Home | Levels |
| :---: | :---: |
| <img src="docs/screenshots/home.png" width="420" alt="Home"> | <img src="docs/screenshots/levels.png" width="420" alt="Levels"> |
| **Lesson** | **Recall check** |
| <img src="docs/screenshots/lesson-first.png" width="420" alt="Lesson"> | <img src="docs/screenshots/recall.png" width="420" alt="Recall check"> |
| **Review** | **Grammar** |
| <img src="docs/screenshots/review.png" width="420" alt="Review"> | <img src="docs/screenshots/grammar.png" width="420" alt="Grammar"> |
| **Passport** | **Reading** |
| <img src="docs/screenshots/passport.png" width="420" alt="Passport"> | <img src="docs/screenshots/reading.png" width="420" alt="Reading"> |
| **Practice** | **Mock exam** |
| <img src="docs/screenshots/practice.png" width="420" alt="Practice"> | <img src="docs/screenshots/mock-exam.png" width="420" alt="Mock exam"> |
| **Stats** | **Backup** |
| <img src="docs/screenshots/stats.png" width="420" alt="Stats"> | <img src="docs/screenshots/backup.png" width="420" alt="Backup"> |

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Tech stack and architecture

**Stack.** C# on .NET 8 with Avalonia 11.3 (the same stack as the other desktop
app), `System.Text.Json` for every file, PDFium through `PDFtoImage` for the
printed-book pages, and the Windows SAPI voice for German speech. No backend, no
account, no telemetry: the only network call the app makes is opening a video in
your browser.

**How it fits together.**

| Layer | Files | What it owns |
| --- | --- | --- |
| Content | `Masar.Core/Content.cs`, `Model.cs` | Parses the level JSON, the themed words and the graded texts. |
| State | `Masar.Core/Store.cs` | All progress in one object, serialised to the phone's own JSON document behind an `IStorage` interface. |
| Scheduling | `Fsrs.cs`, `Grammar.cs` | FSRS-5 for words, per-rule cards for grammar. |
| Evidence | `Passport.cs`, `Reading.cs`, `Exam.cs`, `Quiz.cs`, `Exercises.cs` | What was measured, and the questions that measure it. |
| Output | `Export.cs`, `Backup.cs` | Anki export, search normalisation, backup file and local copies. |
| Look | `Theme.cs`, `Ui.cs`, `PageFrame.cs` | Design tokens and the shared widgets every screen draws with. |
| Screens | `src/Masar.Desktop/Views/` (30 files) | One file per screen, from the home page to the backup page. |
| Desktop services | `Services.cs`, `DesktopSettings.cs` | Speech, file pickers, the reminder, and the per-machine settings. |

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Build and run

<details>
<summary><b>Requirements, commands and what to expect</b></summary>

**Requirements**

- .NET SDK 8.0 or newer.
- Windows x64 to run it; it also builds and runs on Linux and macOS from source.

**Get the code and run it**

```bash
git clone https://github.com/YoussifMedhate/masar-german-desktop.git
cd masar-german-desktop
dotnet run --project src/Masar.Desktop
```

**Build the version you can hand to someone else**

```bash
dotnet publish src/Masar.Desktop -c Release -r win-x64 --self-contained true -o publish/win-x64
```

The result is a folder with `Masar.Desktop.exe` inside; it needs no .NET
installation on the machine. Zip the folder and it runs anywhere on Windows x64.

**Installing it**

Two ways, both in `installer/`:

- `install.ps1` — run it from the published folder (or next to it). It copies
  the app to `%LOCALAPPDATA%\Programs\MasarGerman`, adds a Start menu entry and
  a desktop shortcut, and registers it in Apps & features with an uninstall
  script. Your progress in `%APPDATA%\MasarGerman` is left alone.
- `MasarGerman.iss` — an Inno Setup script that builds a single
  `masar-german-setup-1.0.1.exe` on Windows.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Project structure

```
src/
  Masar.Core/            the model, the store, FSRS-5, quizzes, exercises,
                         the passport, the exam, backup and export
  Masar.Desktop/         the Avalonia app
    Assets/content/      a1.json, a2.json, b1.json, extra_words.json, reading.json
    Assets/Fonts/        Cairo (Arabic + Latin) and the IPA subset
    Views/               one file per screen
    Ui.cs, Theme.cs      the shared widgets and the design tokens
tests/
  Masar.Core.Tests/      25 tests over the store, the scheduler and the screens' numbers
tools/
  Masar.Shots/           renders the README screenshots from the real windows
installer/
  install.ps1            one-file installer for Windows
  MasarGerman.iss        Inno Setup script for a single setup.exe
docs/
  banner.png             the header image
  screenshots/           the screens used above
```

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Content format

<details>
<summary><b>How a level file is shaped</b></summary>

The content files are the Android app's own, byte for byte:

```jsonc
{
  "schemaVersion": 1,
  "level": {
    "code": "A1",
    "title": "A1 — البداية",
    "line": "من أول حرف لحد امتحان A1 كامل.",
    "lessons": [
      {
        "id": "a1-l10",
        "number": 10,
        "title": "…",
        "subtitle": "…",
        "goal": "…",
        "videos": [{ "id": "…", "title": "…", "seconds": 471, "primary": true }],
        "notes": [{ "title": "…", "lines": ["…"] }],
        "words": [{ "de": "die Straße", "ar": "الشارع", "example": "…", "exampleAr": "…", "ipa": "…" }],
        "book": { "start": 5, "end": 8 }
      }
    ],
    "units": [{ "title": "…", "canDo": "…", "from": 1, "to": 6 }]
  }
}
```

`de`, `ar`, `example` and `exampleAr` are required on every word; the optional
fields are omitted rather than guessed, and a file without them loads exactly as
before. `reading.json` holds three texts per level with their questions, and
`extra_words.json` holds the themed word sets.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Progress format

<details>
<summary><b>One file, the same document the phone writes</b></summary>

Progress lives in `%APPDATA%\MasarGerman\progress.json`, and it is the Android
app's format version 8: the finished lessons, every word's FSRS card, the
grammar cards, the checkpoints, the reading results, XP, the study days, your
own words and your notes. A file exported from the phone imports here unchanged,
and the other way round.

Settings that belong to the machine rather than to your progress — the PDF chosen
for each level, the reminder time — live in `desktop-settings.json` beside it, so
the progress file stays exactly the phone's.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Testing

<details>
<summary><b>What the tests cover, and how to run them</b></summary>

40 tests in two projects. `tests/Masar.Core.Tests` runs against the core library with no UI; `tests/Masar.Desktop.Tests` drives the real window headlessly.

```bash
dotnet test tests/Masar.Core.Tests
dotnet test tests/Masar.Desktop.Tests
```

They cover the scheduler (a first answer schedules a card forward, a forgotten
card comes back sooner than a remembered one, the interval grows with
stability), the store (one card per word across lessons, XP paid once, a
progress file that round-trips, a newer file refused), the backup (round trip,
and a checksum that catches a file edited by hand), search normalisation in
Arabic and German, the Anki export, and the three figures on the review and
exam screens:

- `ReviewPlanTests` pins that the whole schedule and one sitting are different
  numbers, that a sitting never exceeds the session cap, and that the daily
  new-word figure never exceeds the cap while his own words are counted apart.
- `ExamPlanTests` pins that the written and speaking times are counted apart,
  that the header label names both, and that speaking is never scored.
- `CapTests` pins the daily new-word cap: answering one of today's new words
  again does not free a place, and the next day starts with a full allowance.

The desktop tests render the real window at 1228x691 (a 1920x1080 laptop at 125%
Windows scaling) and at 900x600, and assert that no screen needs horizontal
scrolling, that every sidebar section is reachable, that no card is nested in
another card, and that a stateful screen keeps its place across a redraw while a
screen opened again starts fresh.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Version and changelog

<details>
<summary><b>Current version and what landed</b></summary>

Current: **1.0.2**.

| Version | What landed |
| --- | --- |
| 1.0.0 | The whole course on Windows: levels, lessons with the printed book and the videos, sittings, the recall check, FSRS-5 review with the daily cap and the session cap, grammar cards, the CEFR passport, unit checkpoints, graded reading and listening, production practice, shadowing, minimal pairs, your own words, search, Anki export, the timed mock exam, the placement test, error diagnosis, XP and stats, the daily plan, backup with five rolling copies, and the reminder through Task Scheduler. |

| 1.0.2 | Review pass at 125% scaling: the sidebar fits without scrolling, word rows are a single card, the printed-book page range keeps its order, the book panel says «افتح», and the German example inside a field hint no longer drags the Arabic brackets. Behaviour: a checkpoint, an exercise, a reading text and a mock exam keep their place across a redraw instead of restarting; the daily new-card cap holds for the whole day even when a new word is answered again. |

| 1.0.1 | The three review and exam figures fixed and pinned by tests: the schedule total and one sitting are labelled apart, the daily new-word figure can no longer read over its cap, and the mock exam header says the 65 minutes are the scored sections, with speaking on top. App icon, a PowerShell installer and an Inno Setup script. |

Still to come: more of the phone's tests ported (223 there, 25 here), and a
signed setup.exe built on Windows from `installer/MasarGerman.iss`.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Troubleshooting

<details>
<summary><b>Things that can go wrong on a Windows machine</b></summary>

**The speaking buttons say there is no German voice.** Text-to-speech uses the
Windows voices. Add one in Settings → Time & language → Speech → Add voices, and
pick German.

**The reminder does not fire.** It is a Task Scheduler entry named
`MasarGermanReminder`. If the machine's policy blocks creating tasks, the app
says so and the reminder is not installed; run the app once and use the daily
plan instead.

**The book pages are blank.** The app reads the PDF you chose for that level. If
the file moved or was renamed, choose it again from the lesson's book panel.

**The window looks small on a high-DPI screen.** The app is per-monitor DPI
aware; on a 125% or 150% display it scales with the system setting.

</details>

<p align="right"><a href="#contents">↑ back to contents</a></p>

## Author

Built by **Youssif Medhate** ([@YoussifMedhate](https://github.com/YoussifMedhate)).

Repository: [YoussifMedhate/masar-german-desktop](https://github.com/YoussifMedhate/masar-german-desktop)

Released under the MIT license. See [LICENSE](LICENSE).
