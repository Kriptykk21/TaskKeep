\# TaskKeep 🏰



\*\*A medieval town builder powered by your real-life tasks.\*\*

Complete quests in real life, earn gold, and grow your own kingdom.



▶️ \*\*\[Try it live](https://kriptykk21.github.io/TaskKeep/)\*\* – works on desktop and installs on iPhone (Safari → Share → Add to Home Screen).



!\[Tests](https://github.com/Kriptykk21/TaskKeep/actions/workflows/deploy.yml/badge.svg)



<p>

&#x20; <img src="docs/screenshots/create.png" width="250" alt="Create your ruler" />

&#x20; <img src="docs/screenshots/quests.png" width="250" alt="Quests screen" />

&#x20; <img src="docs/screenshots/town.png" width="250" alt="Town screen" />

</p>



\## How it works



1\. \*\*Create your ruler\*\*: choose a name, a title (King, Queen or Monarch) and name your town.

2\. \*\*Add quests\*\*: your real-life tasks, sized Small (10 gold), Medium (25) or Big (50).

3\. \*\*Complete them\*\* to earn gold. Daily limits (1 Big, 2 Medium, 5 Small rewards per day) keep it fair.

4\. \*\*Build and upgrade\*\* your Farm, Tavern, Blacksmith, Market and Castle. Each level costs 1.5× more.

5\. Your kingdom is \*\*saved on your device\*\* and works offline.



\## Tech



C# · .NET 11 · Blazor WebAssembly (PWA) · xUnit · GitHub Actions



\## Architecture



| Project | Responsibility |

|---|---|

| `TaskKeep.Core` | All game rules – quests, gold, daily limits, buildings, saving. Plain C#, no UI. |

| `TaskKeep.Web` | Blazor PWA – screens, components and local storage. |

| `TaskKeep.Core.Tests` | 53 xUnit tests covering the game rules. |



\### Design decisions



\- \*\*Game logic separated from UI\*\* – the Core library has no dependency on Blazor, so the same rules can be reused in a future .NET MAUI app.

\- \*\*Testable time\*\* – daily limits use .NET's `TimeProvider`, so tests can move the clock forward a day instantly with `FakeTimeProvider`.

\- \*\*Protected game state\*\* – gold and levels can only change through game actions (`CompleteQuest`, `UpgradeBuilding`), never set directly.

\- \*\*Versioned save data\*\* – the game is saved as snapshot records (DTOs) serialized to JSON, with a version number for future migrations.

\- \*\*Reusable components\*\* – `QuestCard` and `BuildingCard` follow the "data down, events up" pattern with `EventCallback`.

\- \*\*CI/CD\*\* – every push runs all tests on GitHub Actions; the app is only deployed if they pass.



\## Run it locally



```bash

git clone https://github.com/Kriptykk21/TaskKeep.git

cd TaskKeep

dotnet test

cd src/TaskKeep.Web

dotnet watch

```



\## Roadmap



\- \[ ] Optional photo proof for completed quests, with bonus gold

\- \[ ] Illustrated town and buildings using an art asset pack

\- \[ ] Custom ruler avatars

\- \[ ] Sign in with Google and cloud saves

\- \[ ] Google Tasks and Google Calendar sync

\- \[ ] .NET MAUI app reusing `TaskKeep.Core`



\## Author



\*\*Mihály Fábrik\*\* – \[Portfolio](https://kriptykk21.github.io) · \[LinkedIn](https://www.linkedin.com/in/mihaly-fabrik-dev/) · \[GitHub](https://github.com/Kriptykk21)

