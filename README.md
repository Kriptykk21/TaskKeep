I turned my to-do list into a medieval kingdom. 🏰

TaskKeep is a habit and task app disguised as a small city builder. You post quests on a wooden quest board, complete them in real life, earn gold, and grow an isometric town where every building has a job:

🌾 Farms give a daily harvest
🍺 The Tavern unlocks daily habits with streaks
⚒️ The Blacksmith forges permanent upgrades
🛒 The Market has new deals every day
🏰 The Castle hands out achievements and titles

Under the hood:
• C# / .NET 11 and Blazor WebAssembly, installable as a PWA
• All game rules in a separate Core library with no UI, covered by 187 xUnit tests
• Isometric map with free placement: a ghost building follows your finger, StarCraft-style
• Testable time with TimeProvider, a versioned save format (v10, every old save still loads), and deterministic daily deals
• CI/CD with GitHub Actions: tests run on every push, then it deploys to GitHub Pages

Try it on your phone: https://kriptykk21.github.io/TaskKeep/
Code: https://github.com/Kriptykk21/TaskKeep

I'm looking for a junior role as a gameplay programmer or C#/.NET developer in the Frankfurt area or remote. Feedback and connections are very welcome!

#csharp #dotnet #blazor #gamedev #gameplayprogramming #indiedev