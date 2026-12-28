using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>
/// The last thing Aldric says before he leaves: an old saying, a joke about himself,
/// or something about your town and the time of day.
/// To give him more to say, just add a line to one of the lists.
/// </summary>
public static class AdvisorClosings
{
    // The last closings he used, so he doesn't repeat himself too soon.
    private const int RememberCount = 12;
    private static readonly Queue<string> Recent = new();

    public static string Pick(Town town)
    {
        // First choose what kind of closing, so the long lists don't always win.
        List<string> moments = Moments(town).ToList();
        string[] pool = Random.Shared.Next(10) switch
        {
            < 4 => Sayings,
            < 7 => Farewells,
            _ => moments.Count > 0 ? moments.ToArray() : Farewells
        };

        string[] fresh = pool.Where(text => !Recent.Contains(text)).ToArray();
        string chosen = Any(fresh.Length > 0 ? fresh : pool);

        Recent.Enqueue(chosen);
        if (Recent.Count > RememberCount)
        {
            Recent.Dequeue();
        }

        return pool == Sayings ? $"{Any(SayingIntros)} “{chosen}”" : chosen;
    }

    private static string Any(string[] texts) => texts[Random.Shared.Next(texts.Length)];

    // ---------- Closings that fit this moment ----------

    private static IEnumerable<string> Moments(Town town)
    {
        var now = town.Now;

        // The time of day
        if (now.Hour < 5)
        {
            yield return "It is very late. Even my candle is yawning. Go to bed, and that is a royal order. Well, a wizard's order.";
            yield return "The owls and I are awake. What is your excuse?";
        }
        else if (now.Hour < 11)
        {
            yield return "The sun is up, the bread is warm, and the day is all yours.";
            yield return "Start with the smallest quest. The big ones get nervous when they see you winning.";
            yield return "I have been up since dawn. Not by choice. The rooster and I are no longer friends.";
        }
        else if (now.Hour < 18)
        {
            yield return "The day is still young enough for one more quest.";
            yield return "Half the day is behind us. Drink some water, stretch your legs, then onward!";
        }
        else
        {
            yield return "The lanterns are lit. Finish what matters, and let the rest wait for tomorrow.";
            yield return "You have done enough if you have done your best. Enjoy your evening.";
            yield return "Evening already! I shall be by the fire with a book, if you need me.";
        }

        // The day of the week
        if (now.DayOfWeek == DayOfWeek.Monday)
        {
            yield return "Mondays are dragons, my liege. They look big, but they are gone by the evening.";
        }

        if (now.DayOfWeek == DayOfWeek.Friday)
        {
            yield return "It is Friday! The tavern will be full tonight. I will save you a chair.";
        }

        if (now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            yield return "It is the weekend. Resting counts as royal business too.";
        }

        // The town
        if (town.Buildings.Count > 0)
        {
            yield return $"The people of {town.Name} are proud of you. I heard it at the well.";
            yield return "The villagers waved at me this morning. I waved back and dropped my staff.";
        }

        if (town.Buildings.Count >= 5)
        {
            yield return $"Look at {town.Name}! I still remember when it was only grass and one confused goat.";
        }

        if (Has(town, BuildingType.Tavern))
        {
            yield return "If anyone asks, I was not at the tavern. I was studying the soup.";
        }

        if (Has(town, BuildingType.Library))
        {
            yield return "I will be in the library. If you hear snoring, that is deep research.";
        }

        if (Has(town, BuildingType.Blacksmith))
        {
            yield return "The blacksmith offered to fix my staff. With a hammer! I ran.";
        }

        if (Has(town, BuildingType.Market))
        {
            yield return "I bought a magic bean at the market. It is a normal bean. I am very disappointed.";
        }

        if (Has(town, BuildingType.Farm))
        {
            yield return "The farm smells of fresh hay today. Or that is my robe. Hard to say.";
        }

        if (Has(town, BuildingType.Castle))
        {
            yield return "Your castle has a lovely echo. I tested it. The guards asked me to stop.";
        }

        if (town.CompletedQuests.Count() >= 25)
        {
            yield return $"{town.CompletedQuests.Count()} quests completed! The bards are running out of paper.";
        }
    }

    private static bool Has(Town town, BuildingType type) => town.CountOf(type) > 0;

    // ---------- Farewells and jokes, always fitting ----------

    private static readonly string[] Farewells =
    {
        "That is all from me. Now go and make the bards jealous!",
        "Now, if you will excuse me, I have lost my glasses. Again. They are on my nose, are they not?",
        "Go forth! And if you find a purple sock out there, it is mine.",
        "I believe in you. And I am three hundred years old, so I have practice.",
        "May your ink never dry and your tea never go cold.",
        "One quest at a time. That is how I grew this beard, too: one hair at a time.",
        "I would turn your chores into frogs, but then you would have to feed the frogs.",
        "There is no spell for finishing things. I checked. You simply have to begin.",
        "Off you go! I will guard the biscuits. There may be fewer when you return.",
        "Remember to breathe, to drink water, and to never trust a talking cat.",
        "If today goes wrong, we shall call it training and try again tomorrow.",
        "My crystal shows a great day ahead. It also shows fingerprints. I should clean it.",
        "You need no magic for this. But I will wave my staff anyway, just in case.",
        "Great rulers are not born. They get up, sigh, and do the first thing on the list.",
        "Do the quest you like least first. After that, the whole day is dessert.",
        "I am always here if you need me. Mostly because my knees do not like the stairs.",
        "Forgive yourself for yesterday. It is a closed chapter, and a short one.",
        "Now go! I must return to my potion. It is soup. But do not tell anyone.",
        "Be kind to yourself today. That is not advice, it is an enchantment.",
        "Fortune smiles on you, my liege. Or it has something in its teeth.",
        "Onward! And mind the step. I never do.",
        "Every kingdom has bad days. The good ones keep a warm kettle for them.",
        "I once finished everything on my list. I was so shocked that I wrote a new one.",
        "That is my whole report. I practised it in the mirror. Was it good?"
    };

    // ---------- Old sayings ----------

    private static readonly string[] SayingIntros =
    {
        "And remember, as the old saying goes:",
        "As my grandmother used to say:",
        "An old book in my tower says:",
        "The monks have a saying:",
        "I heard this from a travelling bard:",
        "It is carved above the town gate:",
        "My old master always told me:",
        "The dwarves like to say:"
    };

    private static readonly string[] Sayings =
    {
        "A castle is built one stone at a time.",
        "The longest road begins at the town gate.",
        "A full granary sleeps soundly.",
        "Small quests, done daily, make a great kingdom.",
        "The blacksmith does not wait for the iron to cool.",
        "Even the tallest tower casts its shadow from the ground.",
        "A ruler who rests well rules well.",
        "Plant today, and the harvest will remember you.",
        "Many coins make a heavy purse, one at a time.",
        "The river does not hurry, yet it reaches the sea.",
        "A tidy hall welcomes good fortune.",
        "Better a finished cottage than a dreamed palace.",
        "The bell rings for those who listen.",
        "Sharp axes clear the forest. Sharp minds clear the day.",
        "No kingdom was ever won in bed.",
        "A quest begun is half completed.",
        "The wise steward counts twice and spends once.",
        "Fair weather is for working, foul weather for planning.",
        "The market rewards the early riser.",
        "Rest is not idleness: even knights sharpen their swords.",
        "A promise kept is stronger than a castle wall.",
        "One good day is a gift. Two in a row is a habit.",
        "A small lantern is enough for the next step.",
        "The mountain does not get smaller. You get better boots.",
        "He who chases two geese has no dinner.",
        "Slow oxen still plough the whole field.",
        "A crooked fence is better than no fence.",
        "The oak was once a nut that did not give up.",
        "Do not fight the dragon before breakfast.",
        "Even a king must tie his own boots.",
        "Rain makes the farmer smile and the traveller stronger.",
        "An empty page fears the first word most.",
        "The sword rusts in the chest, not in the hand.",
        "Every master was once a terrible apprentice.",
        "A good friend is worth more than a tall wall.",
        "The candle loses nothing by lighting another.",
        "Whoever mends the roof in summer sleeps dry in autumn.",
        "A bridge is crossed one plank at a time."
    };
}