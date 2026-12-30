# TaskKeep 🏰

**A to-do and habit app that looks like a small medieval city builder.**

You post your real tasks on a wooden quest board, finish them in real life, earn gold, and use it to grow your own town. Free, no account, no ads, and it works offline.

### [▶ Visit a finished sample town](https://kriptykk21.github.io/TaskKeep/?visit=1) · [Start your own](https://kriptykk21.github.io/TaskKeep/)

| Town | Quest board | Chronicle |
|---|---|---|
| ![The town](docs/Screenshots/town.jpeg) | ![The quest board](docs/Screenshots/quests.jpeg) | ![The chronicle](docs/Screenshots/chronicles.jpeg) |

> The live demo shows name tags instead of buildings for now. I'm waiting for the artist's permission to publish the pictures online (see [ART-CREDITS.md](ART-CREDITS.md)).

## Interactive, not addictive

TaskKeep should help you with your day, not keep you on your phone. That idea decided what went in, and what stayed out:

- **Daily limits.** Only a few quests of each size pay gold per day, so there's no reason to grind. What you don't use, the Bank keeps for a busy day, so a quiet day is never wasted.
- **Nothing gets taken away.** Your town never shrinks, and harvests wait for you.
- **Friendly reminders.** The advisor tells you what's open today "if you feel like it".
- **No notifications, no ads, nothing to pay for.**
- **A cut feature:** a weekly boss that steals gold if you don't do enough. It was designed and tested, and then left out, because it put pressure on busy weeks.

## Features

- **Quests** in three sizes, with optional steps to tick off, time limits, pictures and photo proof
- **Habits** with streaks, every day or only on chosen days. Rest days never break a streak
- **Focus timer** (Pomodoro) with several rhythms
- **A town you build freely** on an isometric map: place, move, turn and upgrade buildings, draw roads and ponds, fill the streets with houses, clear the forest
- **Land that grows:** from 8 × 8 up to 14 × 14 tiles, with the real trees of the forest on it
- **Roads that grow with the town:** from dirt to royal stone, whenever all buildings reach the next level
- **Every building has a job**

| Building | What it does |
|---|---|
| 🌾 Farm | A harvest of gold every day |
| 🍺 Tavern | Unlocks habits |
| ⚒️ Blacksmith | Permanent upgrades |
| 🛒 Market | New deals every day |
| 📚 Library | Unlocks the focus timer |
| 🏦 Bank | Saves paid quests you didn't use for a busy day |
| 👑 Castle | 21 achievements, titles, and protection for more land |
| 🏠 House | Brings one more villager to your streets |

- **Your own character:** skin, hair, beard, clothes, hats, capes and glasses, more than 14 million combinations, walking through your town
- **Aldric**, an old wizard who greets you once a day and tells you what's new
- **A living town:** villagers who walk on your roads, fish in your ponds and swim there in summer, chimney smoke, birds, and day and night that follow your real clock
- **Two loading screens:** a snail that carries a castle by day, and a stained glass window that lights up piece by piece by night. Both show the real progress
- **Medieval sounds and music** made completely in code, without a single audio file: a lute, a flute, a horn and a drum play seven original songs
- **Backups:** save your kingdom as a file and load it on another device

## How it's built

| | |
|---|---|
| Language and framework | C#, .NET 11, Blazor WebAssembly |
| App type | Progressive Web App: installable, works offline |
| Storage | On the device only. Nothing is sent to a server |
| Tests | 352 xUnit tests |
| CI/CD | GitHub Actions: tests on every push, then deploy to GitHub Pages |

```
src/TaskKeep.Core        All game rules. No UI code, so everything can be tested
src/TaskKeep.Web         The Blazor app: pages, components, CSS, a little JavaScript
tests/TaskKeep.Core.Tests
```

### Some details I'm happy with

- **Time can be tested.** All dates come from a `TimeProvider`, so a test can jump forward a week in one line. Streaks, harvests and deadlines are all tested this way.
- **Old saves keep working.** The save format has a version number, now 22. Every older save is upgraded when it loads.
- **The focus timer doesn't count seconds.** It remembers when it started and works out the rest. That's why it's still right after your phone was locked for an hour.
- **The camera runs in JavaScript.** Dragging and zooming change one CSS transform, so Blazor doesn't have to redraw the town 60 times per second.
- **Roads fit together by themselves.** They are one SVG drawn in tile coordinates and tilted by a matrix, so corners and crossings need no extra pictures.
- **The lute is an algorithm.** Notes come from Karplus-Strong string synthesis with the Web Audio API.

## Run it yourself

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/Kriptykk21/TaskKeep.git
cd TaskKeep
dotnet run --project src/TaskKeep.Web
dotnet test
```

The building pictures aren't in the repository because of their licence. Without them, the app shows name tags instead.

## Credits

- **Graphics created by Penzilla Design** (Medieval City Builder Pack). All details are in [ART-CREDITS.md](ART-CREDITS.md).
- The focus timer was my girlfriend's idea.

Made by **Mihály Fábrik** · [Portfolio](https://kriptykk21.github.io) · [GitHub](https://github.com/Kriptykk21)
