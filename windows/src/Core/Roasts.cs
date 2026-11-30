using System;

namespace BirdcageCore
{
    public static class Roasts
    {
        private static readonly Random Rng = new Random();

        public static readonly string[] BlockedPageHeadlines = new[]
        {
            "NOPE. {TARGET} IS IN THE CAGE.",
            "STEP AWAY FROM THE SLOP TROUGH.",
            "CAUGHT ALT-TABBING TO {TARGET} IN 4K.",
            "NOT TODAY, DOPAMINE GOBLIN.",
            "{TARGET} HAS BEEN PUT IN MAXIMUM SECURITY.",
            "YOUR FUTURE SELF IS BOOING YOU RIGHT NOW.",
            "NICE TRY, IMPULSE CONTROL ZERO.",
            "{TARGET} IS BEHIND BARS FOR YOUR OWN GOOD.",
            "WHOA THERE, LAB RAT. WRONG LEVER.",
            "PUT {TARGET} DOWN AND SLOWLY BACK AWAY.",
        };

        public static readonly string[] BlockedPageSubtitles = new[]
        {
            "Nothing on {TARGET_LOWER} has ever helped you finish a single goal on your list below.",
            "Close the tab. Drink some water. Touch a vegetable. Literally stare at the drywall.",
            "You armed this cage yourself because you knew you couldn't be trusted. And look at you.",
            "Spoiler alert: everyone on {TARGET_LOWER} is still screaming into the void about nothing.",
            "Reflexive Alt-Tab detected. Your prefrontal cortex has filed a missing persons report.",
            "Imagine explaining on your deathbed that you traded your afternoon for {TARGET_LOWER}.",
            "Congratulations, you just tried to speedrun regretting the next 45 minutes.",
            "Ah yes, 'just a quick peek' — famous last words before 2 hours evaporate.",
            "Your attention span is begging for mercy. Do literally one thing on your list below.",
            "The algorithm doesn't love you. It just wants to harvest your eyeballs for ad revenue.",
        };

        public static readonly string[] AppArrestHeadlines = new[]
        {
            "WE ARRESTED {TARGET}.",
            "HANDS OFF {TARGET}, PAL.",
            "{TARGET} TRIED TO ESCAPE THE CAGE.",
            "NICE TRY OPENING {TARGET}.",
            "CAUGHT LAUNCHING {TARGET} IN 4K.",
            "STOP RESISTING. {TARGET} IS DETAINED.",
            "{TARGET} WAS SHOT ON SIGHT.",
        };

        public static readonly string[] AppArrestSubtitles = new[]
        {
            "{TARGET} has been escorted off the premises. Look at your unfinished goals below.",
            "Did you really think launching {TARGET} wouldn't trip the laser grid?",
            "Task Manager isn't coming to save you. Finish one goal first.",
            "{TARGET} is serving hard time in solitary confinement until you earn your freedom.",
            "Your CPU, your RAM, and your dignity all thank you for not opening {TARGET} right now.",
            "Sneaky double-click detected. {TARGET} has been yeeted into the shadow realm.",
            "You caged {TARGET} for a reason, remember? Or did the brainrot already wipe your short-term memory?",
        };

        public static readonly string[] Stage1Roasts = new[]
        {
            "You're really clicking 'Unblock' right now? Look at your goals below. Look them in the eye.",
            "Weak. Truly inspiring levels of zero impulse control.",
            "There is a 99.4% chance that whatever you're about to open will make you dumber and slightly angrier.",
            "Ah yes, 'just a quick check' — the three most expensive words in human history.",
            "Oh no, 15 seconds of boredom! Quick, flood the brain with synthetic garbage!",
            "You had ONE job: sit still and do your own work. And here we are.",
            "If procrastination were an Olympic sport, you'd still miss the podium because you were scrolling.",
            "Blink twice if the algorithm is holding your free will hostage.",
        };

        public static readonly string[] Excuses = new[]
        {
            "I experienced 9 seconds of mild boredom and panicked",
            "I have deluded myself into thinking scrolling distractions counts as 'research'",
            "Someone might be wrong on the internet and only I can save them",
            "I'm genuinely done with my goals for today (narrator: they were not)",
            "I just need 'one quick dopamine hit' (I am lying to a piece of software)",
        };

        public static readonly string[] Confessions = new[]
        {
            "I am abandoning my actual goals because fifteen seconds of quiet broke my brain and I need the dopamine slot machine.",
            "Nothing in my cage has ever helped me achieve anything, yet here I am crawling back like a Victorian orphan begging for slop.",
            "I admit that Alt-Tabbing to distractions is a nervous tic, not a strategy, and I am choosing brainrot over finishing what I started.",
            "I voluntarily locked myself out of this garbage to protect my own focus, and now I am humiliating myself in public to get back in.",
            "My attention span is currently weaker than wet tissue paper, and instead of doing one useful thing, I am begging a tray icon for mercy.",
        };

        public static readonly string[] DodgeButtonLabels = new[]
        {
            "I need slop",
            "Feed me garbage",
            "Yes, I'm weak",
            "One quick peek",
            "Open the trough",
        };

        public static readonly string[] DodgeTaunts = new[]
        {
            "Click the tiny button 5 times to prove how desperate you are for cheap dopamine.",
            "1/5 — Look at you chasing pixels around a box like a starved lab rat.",
            "2/5 — Imagine if you put half this effort into the goals you wrote down.",
            "3/5 — Your ancestors survived winters and wars. You can't survive 10 minutes without a feed.",
            "4/5 — One more click and your last shred of self-respect evaporates.",
            "5/5 — Incredible commitment to self-sabotage. Moving on.",
        };

        public static readonly string[] MathWrongRoasts = new[]
        {
            "Wrong. Maybe stay locked in until the remaining two brain cells finish booting.",
            "Nope. Fresh problem. Clearly your brain is already fried — you definitely don't need distractions.",
            "Not even close. You can't multiply two numbers and you want unrestricted internet?",
            "Incorrect. Your math is actively suffering from timeline withdrawal.",
            "Embarrassing. Put the mouse down and try using the prefrontal cortex this time.",
        };

        public static readonly string[] HoldTickerThresholds = new[]
        {
            "0.0|Hold the button for 15 unbroken seconds while staring at your unfinished goals.",
            "2.5|3s in... you could literally be doing anything productive right now.",
            "5.5|6s in... go drink a glass of water. Stretch your spine. Anything but this.",
            "8.5|9s in... wow, you're really committing to throwing away your focus, huh.",
            "11.5|12s in... three seconds left to walk away with your dignity intact.",
            "14.0|14s... fine. You earned your slop. Don't say I didn't warn you.",
        };

        public static readonly string[] BailoutPraise = new[]
        {
            "Good call. Back to actually getting things done.",
            "Dignity preserved. Go crush your goals.",
            "Impulse defeated. The slop trough can wait.",
            "Rare W for the prefrontal cortex.",
            "Respect. You stared into the abyss and walked away.",
        };

        public static readonly string[] PartingShots = new[]
        {
            "Cage opened. Enjoy 45 minutes of regretting your choices. You'll be back.",
            "Unblocked. May the distractions be worth whatever you were supposed to finish today.",
            "Cage opened. Don't forget to lock it again once you remember why you hate that website.",
            "You're free. Go waste the exact amount of time you swore you wouldn't.",
        };

        public static readonly string[] MasterSwitchRoasts = new[]
        {
            "MASTER SWITCH PULLED. Zero steps, zero shame, 100% emergency freedom. (Coward counter +1.)",
            "EJECT! EJECT! All cages blown open cleanly. Hope it was an actual emergency and not a weak moment.",
            "Master Off activated. Birdcage has stood down completely. Dignity status: filed under 'maybe tomorrow'.",
            "Panic lever pulled. Every lock evaporated. Go handle your business (or go doomscroll, I'm not your dad).",
        };

        public static string Random(string[] items)
        {
            if (items == null || items.Length == 0)
            {
                return "";
            }
            lock (Rng)
            {
                return items[Rng.Next(items.Length)];
            }
        }

        public static string FormatTargetRoast(string template, string targetName)
        {
            string clean = string.IsNullOrWhiteSpace(targetName) ? "DISTRACTIONS" : targetName.Trim();
            return template
                .Replace("{TARGET}", clean.ToUpperInvariant())
                .Replace("{TARGET_LOWER}", clean.ToLowerInvariant());
        }

        public static string SpecificSiteFlavor(string targetPattern)
        {
            string lower = (targetPattern ?? "").ToLowerInvariant();
            if (lower.Contains("x.com") || lower.Contains("twitter"))
                return "Everyone on X is still rage-baiting each other over the exact same nonsense from 4 hours ago.";
            if (lower.Contains("reddit"))
                return "Nobody in that Reddit thread has touched grass or achieved anything since 2019.";
            if (lower.Contains("youtube") || lower.Contains("youtu.be"))
                return "A 47-minute video essay about a forgotten 2008 sitcom will NOT finish your goals.";
            if (lower.Contains("instagram") || lower.Contains("tiktok"))
                return "Vertical short-form videos are literally an industrial-grade brain smoother. Step back.";
            if (lower.Contains("twitch"))
                return "Watching someone else play games while you avoid your own life is peak irony.";
            if (lower.Contains("discord"))
                return "The group chat is just recycled memes and people avoiding their own responsibilities. Lock in.";
            if (lower.Contains("steam") || lower.Contains("riot") || lower.Contains("epic") || lower.Contains("valorant") || lower.Contains("league"))
                return "One 'quick match' is never one match. It's 3 losses and 2am regret. Finish your goals first.";
            if (lower.Contains("spotify"))
                return "Wait, you caged Spotify?! Brutal. Respect the monk-mode silence.";
            if (lower.Contains("netflix") || lower.Contains("hulu") || lower.Contains("primevideo") || lower.Contains("disney"))
                return "You're not 'taking a quick break' with a whole TV episode. Back to work.";
            if (lower.Contains("linkedin"))
                return "Nobody needs to read 'What getting rejected from a bakery taught me about B2B SaaS' right now.";
            if (lower.Contains("hackernews") || lower.Contains("ycombinator"))
                return "Reading comments about Rust vs Go isn't shipping your own project.";
            if (lower.Contains("facebook") || lower.Contains("9gag") || lower.Contains("pinterest"))
                return "Seriously? You're letting THAT break your focus streak? Have some standards.";
            if (lower.Contains("telegram") || lower.Contains("whatsapp") || lower.Contains("slack"))
                return "If the building isn't literally on fire, that chat message can wait 25 minutes.";
            return null;
        }
    }
}
