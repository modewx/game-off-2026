using System.Linq;
using static RuleGraphBuilder;

// The court: where everyone is in each phase of the day, what they say, and what the songs do.
// A character with two entries that could apply at once follows the one that checks more (a storyline check beats any
// number of facts), so entries here are written to differ in that, or to exclude each other.
internal static partial class StoryGraphBuilder
{
    // Navigation points (Tools > Rules > Set Up Story Scene adds the ones the scene is missing).
    private const string Throne = "P1_King_Throne", QueensThrone = "P1_Queen_Throne", StairsTop = "P1_King_StairsTop",
        BelowStairs = "P1_Visitor_BelowStairs", Waiting = "P1_Chancellor_Waiting", ByKing = "P1_Commander_ByKing",
        TreasurerSpot = "P1_Chancellor_AtTreasurerSpot", KingsRoom = "Bern_Main_KingsRoom",
        NorthTableLeft = "Bern_Main_NorthTable_Left", NorthTableRight = "Bern_Main_NorthTable_Right",
        SouthTable = "Bern_Main_SouthTable_Right", Gallery = "Bern_Gallery_Middle_Right",
        Bathroom = "Bern_Gallery_Bathroom_Right",
        CarpetNorth = "Bern_Main_Carpet_North", CarpetCenter = "Bern_Main_Carpet_Center",
        TablesLeft = "Bern_Main_BetweenTables_Left", TablesRight = "Bern_Main_BetweenTables_Right",
        UnderGallery = "Bern_Main_UnderGallery_NorthDoor_Left", Statue = "Bern_Main_NorthStatue_Left",
        SouthDoor = "Bern_Main_SouthDoor_Left",
        DevilSpot = "Story_Devil_Intro", PlayerSpot = "Main Character", KnightAlone = "Story_Knight_Alone";

    // The partner spots beside a navpoint, for talks.
    private static string Beside(string spot) => spot + "_B";
    private static string Third(string spot) => spot + "_C";

    private const int WineRounds = 12;

    private static void Court()
    {
        TutorialChain(true);
        TutorialChain(false);
        KingDay();
        QueenDay();
        KnightDay();
        PrincessDay();
        DuchessDay();
        CommanderDay();
        PriestDay();
        ChancellorDay();
        TreasurerDay();
        InquisitorDay();
        Moods();
    }

    // Flirting, confession, bathroom, gossip and the telling-off. In the tutorial it lasts all day and only the player
    // moves it on; from chapter 1 it plays in the first phase, moved on by timers as well.
    private static void TutorialChain(bool tutorial)
    {
        int to = tutorial ? End : P2;
        string suffix = tutorial ? "_Ch0" : "";
        Condition chapter = tutorial ? InChapter(0) : NotChapter(0);

        // Knight
        TalkEntry(Knight, P1, to, "Kn_Flirt" + suffix, "T02", SouthTable, If(chapter), Hush("T02-H1", "T02-H3"), null,
            new[] { "T02-Q1", "T02-Q2", "T02-Q3", "T02-Q4", "T02-Q5", "T02-Q6", "T02-Q7", "T02-Q8" },
            new[] { Set(Knight, Confession, 1) });
        Entry(Knight, P1, to, "Kn_Ask" + suffix, Beside(Gallery), If(chapter, FactIs(Knight, Confession, 1), AtLeast(King, AudienceStep, 2)),
            Scene(Knight, P1, to, Beside(Gallery), "T04", new[] { "T04-1", "T04-2", "T04-3", "T04-4" }, 1.8f, Set(Knight, Confession, 2)));
        TalkEntry(Knight, P1, to, "Kn_Bath" + suffix, "T05", Beside(Bathroom), If(chapter, FactIs(Knight, Confession, 2)),
            Hush("T05-H1", "T05-H3"), null,
            new[] { "T05-Q1", "T05-Q2", "T05-Q3", "T05-Q4", "T05-Q5", "T05-Q6", "T05-Q7", "T05-Q8" },
            new[] { State(Knight, EmotionalState.Sad), Set(Knight, Confession, 3) });
        // On his own near the gossip, after telling the Father (said on the way out) that he'll go cry.
        Entry(Knight, P1, to, "Kn_Cry" + suffix, KnightAlone, If(chapter, AtLeast(Knight, Confession, 3)),
            Auto(Role.Default, Spoken("T05-A1"), 1, starts: ChatterStart.Whenever), Feels(EmotionalState.Sad));

        // Princess
        if (tutorial) Entry(Princess, P1, to, "Prn_Flirt" + suffix, Beside(SouthTable), If(chapter), Hush("T02-H2"));
        else
            Entry(Princess, P1, to, "Prn_Flirt", Beside(SouthTable), If(chapter, FactIs(Knight, Confession, 0)),
                Timer("Prn_Flirt", 12f, new[] { "T02-H2" }, Set(Knight, Confession, 1)));
        TalkEntry(Princess, P1, to, "Prn_Gossip" + suffix, "T06", Beside(SouthTable),
            tutorial ? If(chapter, AtLeast(Knight, Confession, 3), NotHeard(Princess, Girlfriend))
                : If(chapter, NotChapter(3), AtLeast(Knight, Confession, 3), NotHeard(Princess, Girlfriend)),
            Hush("T06-H2"), null, new[] { "T06-Q1", "T06-Q2", "T06-Q3", "T06-J", "T06-Q4", "T06-Q5" }, new[]
            {
                OnSong(Girlfriend, All(Replies("T06-R1", "T06-R2"), State(Princess, EmotionalState.Angry))),
                Herring(KingKnows, "RH08"),
            });
        // Once the song lands she leaves the Duchess and goes over to him.
        Entry(Princess, P1, to, "Prn_TellOff" + suffix, Beside(KnightAlone), If(chapter, Heard(Princess, Girlfriend), No(Knight, ToldOff)),
            Scene(Princess, P1, to, Beside(KnightAlone), "T08", new[] { "T08-1", "T08-2", "T08-3", "T08-4", "T08-5" }, 0f,
                State(Knight, EmotionalState.Sad), Set(Knight, ToldOff)));

        // Duchess
        Entry(Duchess, P1, to, "D_Start" + suffix, Third(SouthTable),
            tutorial ? If(chapter) : If(chapter, FactIs(Knight, Confession, 3, NumberCompare.Below)));
        if (tutorial)
            Entry(Duchess, P1, to, "D_Gossip" + suffix, Third(SouthTable), If(chapter, AtLeast(Knight, Confession, 3)),
                Hush("T06-H1"), Feels(EmotionalState.Happy));
        else
        {
            Entry(Duchess, P1, to, "D_Gossip", Third(SouthTable),
                If(chapter, NotChapter(3), AtLeast(Knight, Confession, 3), No(Duchess, Boasting)),
                Timer("D_Gossip", 3f, new[] { "T06-H1" }, Set(Duchess, Boasting)), Feels(EmotionalState.Happy));
            Entry(Duchess, P1, to, "D_Gossip3", Third(SouthTable),
                If(InChapter(3), AtLeast(Knight, Confession, 3), No(Duchess, Boasting)),
                Timer("D_Gossip3", 8f, new[] { "CK01-H1" }, Set(Duchess, Boasting)), Feels(EmotionalState.Happy));
        }

        // Priest: called away to the bathroom
        Entry(Priest, P1, to, "Pr_Bath" + suffix, Bathroom, If(chapter, FactIs(Knight, Confession, 2)),
            tutorial ? Hush("T05-H2")
                : Timer("Pr_Bath", 6f, new[] { "T05-H2" }, State(Knight, EmotionalState.Sad), Set(Knight, Confession, 3)));

        // From chapter 3 the gossip is about the Inquisitor.
        if (!tutorial)
            TalkEntry(Princess, P1, to, "Prn_Gossip3", "CK01", Beside(SouthTable),
                If(InChapter(3), AtLeast(Knight, Confession, 3), NotHeard(Princess, Girlfriend)),
                null, null, new[] { "CK01-Q1", "CK01-Q2", "CK01-Q3" });
    }

    private static void KingDay()
    {
        // Phase 1: the audiences, then calling for wine.
        TalkEntry(King, P1, P2, "K_Throne", "RA01", Throne, If(FactIs(King, AudienceStep, 0)), Hush("RA01-H2"), FromChapter(1),
            new[] { "RA01-Q1", "RA01-Q2", "RA01-Q3", "RA01-Q4", "RA01-Q5", "RA01-Q6" }, cue: Starts(drunk: DrunkLevel.Tipsy));
        TalkEntry(King, P1, P2, "K_AudPr", "CB01", StairsTop, If(FactIs(King, AudienceStep, 1)), Hush("CB01-H2"), FromChapter(1),
            new[] { "CB01-Q1", "CB01-Q2", "CB01-Q3", "CB01-Q4", "CB01-Q5", "CB01-Q6" });
        TalkEntry(King, P1, P2, "K_AudCh", "CB03", StairsTop, If(FactIs(King, AudienceStep, 2)), Hush("CB03-H1"), FromChapter(1),
            new[] { "CB03-Q1", "CB03-Q2", "CB03-Q3", "CB03-Q4", "CB03-Q5", "CB03-Q6" });
        TalkEntry(King, P1, P2, "K_AudCo", "CB04", StairsTop, If(FactIs(King, AudienceStep, 3)), Hush("CB04-H2"), FromChapter(1),
            new[] { "CB04-Q1", "CB04-Q2", "CB04-Q3", "CB04-Q4", "CB04-Q5", "CB04-Q6", "CB04-Q7", "CB04-Q8", "CB04-Q9" });
        Entry(King, P1, P2, "K_Sober", StairsTop, If(Yes(Commander, Distracted)),
            Scene(King, P1, P2, null, "CB13", new[] { "CB13-4", "CB13-5" }, 0f));
        Entry(King, P1, P2, "K_Wine", StairsTop, If(AtLeast(King, AudienceStep, 4), No(Commander, Distracted)),
            Auto(Role.Default, string.Join("\n", Pick("CB05-1", "CB05-3", "CB05-5", "CB05-7").Select(l => Said(l.text, 2.5f) + "\n" + Pause(3.5f))), -1));

        // Phase 2: the Treasurer's pitch.
        Entry(King, P2, P3, "K_P2Sober", StairsTop, If(Yes(Commander, Distracted)), Hush("CB08B-H1"),
            Cue(State(Role.Default, EmotionalState.Neutral, DrunkLevel.Sober)));
        Entry(King, P2, P3, "K_P2", StairsTop, null, Timer("K_P2", 45f, new[] { "CB08-H2" }, Set(King, PitchDone)),
            Cue(State(Role.Default, drunk: DrunkLevel.Drunk)));

        // Phase 3: wasted on the throne, taken to bed, or blessing the lovers.
        Entry(King, P3, P4, "K_P3", Throne, null, Auto(Role.Default, Spoken("RA03-1", "RA03-2", "RA03-3"), 1),
            Cue(State(Role.Default, drunk: DrunkLevel.Wasted)));
        Entry(King, P3, P4, "K_Blessed", StairsTop, If(Yes(Queen, Confessed), No(King, KingRests)),
            Timer("K_Blessed", 5f, null, Set(King, KingRests)));
        Hidden(King, P3, P4, "K_Rest", KingsRoom, If(Yes(King, KingRests)));
        Entry(King, P3, P4, "K_P3Sober", Throne, If(Yes(Commander, Distracted), No(King, KingRests), No(Queen, Confessed)));

        // Phase 4: alone with the speech.
        Hidden(King, P4, P5, "K_P4", KingsRoom, null);

        // Phase 5: the speech.
        Entry(King, P5, End, "K_S1", StairsTop, null,
            Auto(Role.Default, Pause(3f) + "\n" + Spoken("SL01-1", "SL01-2", "SL01-3", "SL01-4", "SL01-5", "SL01-6"), 1),
            Cue(State(Role.Default, drunk: DrunkLevel.Drunk)),
            Talk(King, P5, End, StairsTop, "SL01", FromChapter(1), false,
                new[] { "SL01-1", "SL01-2", "SL01-3", "SL01-4", "SL01-5", "SL01-6" }));
        Hidden(King, P5, End, "K_Dead", KingsRoom, If(Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)));
        Entry(King, P5, End, "K_S3", StairsTop, If(Yes(Queen, Confessed), Heard(Inquisitor, OnYourSide)),
            Scene(King, P5, End, StairsTop, "SL04", new[] { "SL04-1", "SL04-2", "SL04-3" }, 0f, Set(King, SpeechGood)));
    }

    private static void QueenDay()
    {
        Entry(Queen, P1, P2, "Q_Throne", QueensThrone, If(FactIs(King, AudienceStep, 0)),
            Timer("Q_Throne", 10f, new[] { "RA01-H1" }, Set(King, AudienceStep, 1)));
        Entry(Queen, P1, P2, "Q_Stay", QueensThrone, null, Starts(EmotionalState.Sad));

        Entry(Queen, P2, P3, "Q_Tryst", UnderGallery, null, Feels(EmotionalState.Happy));

        TalkEntry(Queen, P3, P4, "Q_P3", "RA04", CarpetNorth, null, Hush("RA04-H1"), FromChapter(2),
            new[] { "RA04-Q1", "RA04-Q2", "RA04-Q3", "RA04-J", "RA04-Q4", "RA04-Q5" }, new[]
            {
                // The lovers only dare while the King is sober enough to hear them.
                OnSong(KingKnows, Under(If(Yes(Commander, Distracted)), Set(Queen, Confessing)),
                    Under(If(No(Commander, Distracted)), Set(Queen, HoldBack))),
                Herring(Approved, "RH09"), Herring(OnYourSide, "RH10"), Herring(Forgiveness, "RH11"),
            }, Feels(EmotionalState.Sad));
        TalkEntry(Queen, P3, P4, "Q_Hold", "RA04X", CarpetNorth, If(Yes(Queen, HoldBack)), null, null,
            new[] { "RA04-X1", "RA04-X2", "RA04-X3" }, autoStarts: true);
        Entry(Queen, P3, P4, "Q_Confess", ByKing, If(Yes(Queen, Confessing), No(Queen, Confessed)),
            Scene(Queen, P3, P4, null, "RA05", new[] { "RA05-1", "RA05-2", "RA05-3", "RA05-4", "RA05-5", "RA05-6", "RA05-7", "RA05-8" }, 0f,
                State(King, EmotionalState.Happy, DrunkLevel.Sober), State(Queen, EmotionalState.Happy),
                State(Knight, EmotionalState.Happy), Set(Queen, Confessed)));
        Entry(Queen, P3, P4, "Q_After", ByKing, If(Yes(Queen, Confessed)));

        Entry(Queen, P4, P5, "Q_Solo", CarpetCenter, null, Auto(Role.Default, Spoken("RA08-1"), 1), Dances(EmotionalState.Sad));
        TalkEntry(Queen, P4, P5, "Q_Dance", "SD1", CarpetCenter, If(Yes(Queen, Confessed)), Hush("SD1-H2"), null,
            new[] { "SD1-Q1", "SD1-Q2", "SD1-Q3", "SD1-Q4", "SD1-Q5", "SD1-Q6", "SD1-J" }, cue: Dances(EmotionalState.Happy));

        Entry(Queen, P5, End, "Q_CutIn", ByKing, null, After("Q_CutIn", 45f, new[] { "SL01-7" }, Set(Queen, SentHome)));
        TalkEntry(Queen, P5, End, "Q_S2", "SL02", ByKing, If(Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)),
            Auto(Role.Default, Spoken("SL02-1", "SL02-2", "SL02-3"), 1), FromChapter(1),
            new[] { "SL02-1", "SL02-2", "SL02-3", "SL02-4" });
        Entry(Queen, P5, End, "Q_S3", ByKing, If(Yes(Queen, Confessed), Heard(Inquisitor, OnYourSide)));
    }

    private static void KnightDay()
    {
        Entry(Knight, P2, P3, "Kn_Tryst", Beside(UnderGallery), null,
            Scene(Knight, P2, P3, null, "RA02", new[] { "RA02-1", "RA02-2", "RA02-3", "RA02-4", "RA02-5" }, 0f),
            Feels(EmotionalState.Happy));

        Entry(Knight, P3, P4, "Kn_P3", Beside(CarpetNorth), null,
            Timer("Kn_P3", 50f, new[] { "RA04-H2" }, Set(Knight, RestStep, 1)), Feels(EmotionalState.Sad));
        Entry(Knight, P3, P4, "Kn_Confess", Beside(ByKing), If(Yes(Queen, Confessing), No(Queen, Confessed)));
        Entry(Knight, P3, P4, "Kn_After", Beside(ByKing), If(Yes(Queen, Confessed)));
        Entry(Knight, P3, P4, "Kn_Rest", Beside(ByKing), If(FactIs(Knight, RestStep, 1), No(Commander, Distracted)),
            Scene(Knight, P3, P4, null, "RA07", new[] { "RA07-1", "RA07-2", "RA07-3", "RA07-4" }, 0f,
                Set(King, KingRests), Set(Knight, RestStep, 2)));
        Entry(Knight, P3, P4, "Kn_RestSober", Beside(ByKing), If(FactIs(Knight, RestStep, 1), Yes(Commander, Distracted)),
            Scene(Knight, P3, P4, null, "RA06", new[] { "RA06-1", "RA06-2" }, 0f, Set(King, KingRests), Set(Knight, RestStep, 2)));
        Entry(Knight, P3, P4, "Kn_ToRoom", KingsRoom, If(FactIs(Knight, RestStep, 2)));

        Hidden(Knight, P4, P5, "Kn_Guard", KingsRoom, null);
        Entry(Knight, P4, P5, "Kn_Dance", Beside(CarpetCenter), If(Yes(Queen, Confessed)), Hush("SD1-H1"), Dances(EmotionalState.Happy));

        TalkEntry(Knight, P5, End, "Kn_Speech", "CK04B", Beside(ByKing), null, Under(If(InChapter(3)), Hush("CK04B-H1")),
            If(InChapter(3)), new[] { "CK04B-Q1", "CK04B-Q2", "CK04B-J" });
        Entry(Knight, P5, End, "Kn_S2", Beside(ByKing), If(Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)),
            After("Kn_S2", 45f, new[] { "SL02-4" }, Set(Knight, DeathAnnounced)));
        Entry(Knight, P5, End, "Kn_S3", Beside(ByKing), If(Yes(Queen, Confessed), Heard(Inquisitor, OnYourSide)));
    }

    private static void PrincessDay()
    {
        Entry(Princess, P1, P2, "Prn_Wait", Beside(SouthTable), null, Starts(EmotionalState.Happy));
        Entry(Princess, P2, P4, "Prn_Day", Beside(SouthTable), null);
        Entry(Princess, P4, P5, "Prn_P4", Beside(SouthTable), null, Dances(EmotionalState.Neutral));
        TalkEntry(Princess, P4, P5, "Prn_Doors", "SD4", Beside(SouthTable), If(Yes(Queen, Confessed)), null, null,
            new[] { "SD4-Q1", "SD4-Q2", "SD4-Q3", "SD4-J" }, cue: Dances(EmotionalState.Neutral));
    }

    private static void DuchessDay()
    {
        string[] boast = { "CB06-Q1", "CB06-Q2", "CB06-Q3", "CB06-J", "CB06-Q4", "CB06-Q5", "CB06-Q6", "CB06-Q7" };

        Entry(Duchess, P1, P4, "D_Free", NorthTableRight, If(Yes(Commander, Distracted)), Feels(EmotionalState.Happy));
        TalkEntry(Duchess, P1, P4, "D_Caught", "CB09", NorthTableLeft, If(Heard(Duchess, NoMoney), No(Commander, Distracted)),
            Hush("CB09-H1", "CB09-H2"), FromChapter(1), new[] { "CB09-Q1", "CB09-Q2", "CB09-Q3", "CB09-Q4", "CB09-Q5" },
            new[] { Herring(ChurchMoney, "RH04") });
        TalkEntry(Duchess, P1, P2, "D_Boast", "CB06", NorthTableLeft,
            If(Yes(Duchess, Boasting), No(Commander, Distracted), NotHeard(Duchess, NoMoney)),
            Hush("CB06-H2"), FromChapter(1), boast, new[]
            {
                OnSong(NoMoney, All(Replies("CB09-R1"), State(Commander, EmotionalState.Sad))),
                OnSong(Forgiveness, All(Replies("CB13-1", "CB13-2", "CB13-3"), Set(Commander, Distracted),
                    State(Commander, EmotionalState.Happy))),
                Herring(Approved, "RH01"), Herring(Girlfriend, "RH02"), Herring(ChurchMoney, "RH03"),
            }, Feels(EmotionalState.Neutral));
        TalkEntry(Duchess, P2, P4, "D_Boast23", "CB06", NorthTableLeft, null, Hush("CB06-H2"), FromChapter(1), boast, new[]
        {
            OnSong(NoMoney, All(Replies("CB09-R1"), State(Commander, EmotionalState.Sad))),
            Herring(Forgiveness, "RH15"), // too late to pull the Commander away
            Herring(Approved, "RH01"), Herring(Girlfriend, "RH02"), Herring(ChurchMoney, "RH03"),
        });

        // Phase 4: the dance.
        TalkEntry(Duchess, P4, P5, "D_Dance", "CB11", TablesLeft, null, null, FromChapter(1),
            new[] { "CB11-Q1", "CB11-J", "CB11-Q2" }, new[]
            {
                OnSong(NoMoney, All(Replies("CB09-R1"), State(Commander, EmotionalState.Sad, activity: Activity.None),
                    State(Duchess, activity: Activity.None))),
                Herring(Approved, "RH07"),
            }, Dances());
        TalkEntry(Duchess, P4, P5, "D_DanceCaught", "CB11_Caught", TablesLeft, If(Heard(Duchess, NoMoney), No(Queen, Confessed)),
            null, FromChapter(1), new[] { "CB11-Q3", "CB11-Q4", "CB11-Q5" }, new[]
            {
                OnSong(ChurchMoney, All(Replies("CB12-R1", "CB12-R2"), Set(Devil, PriestSolved), Set(Commander, ToPriest),
                    State(Commander, EmotionalState.Happy, activity: Activity.None))),
                Herring(Approved, "RH07"),
            }, Cue(State(Role.Default, activity: Activity.None)));
        Entry(Duchess, P4, P5, "D_Doors", Third(SouthTable), If(Yes(Queen, Confessed)), Hush("SD4-H1"));
    }

    private static void CommanderDay()
    {
        Entry(Commander, P1, P2, "C_Wait", ByKing, null, Starts(EmotionalState.Happy));
        Entry(Commander, P1, P2, "C_Aud", BelowStairs, If(FactIs(King, AudienceStep, 3)),
            Timer("C_Aud", 12f, new[] { "CB04-H1" }, Set(King, AudienceStep, 4)));

        // Boasting at the table, interrupted by calls for wine. Each wait only fires once a day, so the rounds are unrolled.
        for (int round = 0; round < WineRounds; round++)
        {
            bool even = round % 2 == 0;
            Entry(Commander, P1, P4, $"C_Table_{round}", Beside(NorthTableLeft),
                If(AtLeast(King, AudienceStep, 4), FactIs(Commander, WineStep, 2 * round), No(Commander, Distracted)),
                Timer($"C_Table_{round}", 15f, new[] { "CB06-H1", "CB09-H1", "CB06-H3" },
                    new[] { Get(even ? "CB05-2" : "CB05-6").text }, Set(Commander, WineStep, 2 * round + 1)));
            Entry(Commander, P1, P4, $"C_Run_{round}", ByKing,
                If(FactIs(Commander, WineStep, 2 * round + 1), No(Commander, Distracted)),
                After($"C_Run_{round}", 0f, new[] { even ? "CB05-4" : "CB05-8" }, Set(Commander, WineStep, 2 * round + 2)));
        }
        // From chapter 3 the second run passes the Inquisitor, who is across the room: both are said from where they stand.
        Entry(Commander, P1, P4, "C_Run_1_Ch3", ByKing, If(InChapter(3), FactIs(Commander, WineStep, 3), No(Commander, Distracted)),
            Scene(Commander, P1, P4, null, "CK02", new[] { "CK02-1", "CK02-2" }, 0f, Set(Commander, WineStep, 4)));

        Entry(Commander, P1, P4, "C_Priest", Beside(Gallery), If(Yes(Commander, Distracted)));
        Entry(Commander, P2, P4, "C_Idle", ByKing, null);

        // Phase 4: the dance.
        Entry(Commander, P4, P5, "C_Dance", Beside(TablesLeft), null, Hush("CB11-H1"), Dances(EmotionalState.Happy));
        Entry(Commander, P4, P5, "C_DanceCaught", Beside(TablesLeft),
            If(Heard(Duchess, NoMoney), No(Commander, ToPriest), No(Queen, Confessed)), Hush("CB11-H2"),
            Cue(State(Role.Default, activity: Activity.None)));
        Entry(Commander, P4, P5, "C_Pitch", Beside(Gallery), If(Yes(Commander, ToPriest)), Hush("CB12-H1"));
        Entry(Commander, P4, P5, "C_Party", Beside(NorthTableRight), If(Yes(Queen, Confessed), No(Commander, ToPriest)),
            Dances(EmotionalState.Happy));
    }

    private static void PriestDay()
    {
        string[] sulk = { "CB02-Q1", "CB02-Q2", "CB02-Q3", "CB02-Q4", "CB02-Q5" };
        Condition[] open = FromChapter(1).Append(No(Devil, PriestSolved)).ToArray();
        Spec Sad() => Under(If(No(Commander, Distracted)), Feels(EmotionalState.Sad));

        Entry(Priest, P1, P2, "Pr_Wait", BelowStairs, null);
        Entry(Priest, P1, P2, "Pr_Aud", BelowStairs, If(FactIs(King, AudienceStep, 1)),
            Timer("Pr_Aud", 8f, new[] { "CB01-H1" }, Set(King, AudienceStep, 2)));
        Entry(Priest, P1, P2, "Pr_Sulk", Gallery, If(AtLeast(King, AudienceStep, 2)), Hush("CB02-H1", "CB02-H2"), Sad(),
            Talk(Priest, P1, P2, Gallery, "CB02", open, false, sulk));
        Entry(Priest, P2, P5, "Pr_SulkDay", Gallery, null, Hush("CB02-H1", "CB02-H2"), Sad(),
            Talk(Priest, P2, P5, Gallery, "CB02", open, false, sulk));

        // Phase 4: the pitch, or the full church.
        TalkEntry(Priest, P4, P5, "Pr_Pitch", "CB12", Gallery, If(Yes(Commander, ToPriest)), Hush("CB12-H2"), FromChapter(1),
            new[] { "CB12-Q1", "CB12-Q2", "CB12-Q3", "CB12-Q4", "CB12-Q5", "CB12-Q6", "CB12-Q7", "CB12-Q8", "CB12-Q9" },
            cue: Under(If(Ready(Role.Default)), Feels(EmotionalState.Happy)));
        TalkEntry(Priest, P4, P5, "Pr_Party", "SD3", NorthTableRight, If(Yes(Queen, Confessed), No(Commander, ToPriest)),
            Hush("SD3-H1"), null, new[] { "SD3-Q1", "SD3-Q2", "SD3-Q3", "SD3-J" }, cue: Dances(EmotionalState.Happy));
    }

    private static void ChancellorDay()
    {
        Entry(Chancellor, P1, P2, "Ch_Wait", Waiting, null);
        Entry(Chancellor, P1, P2, "Ch_Aud", BelowStairs, If(FactIs(King, AudienceStep, 2)),
            Timer("Ch_Aud", 10f, new[] { "CB03-H2" }, Set(King, AudienceStep, 3)));
        Entry(Chancellor, P1, P2, "Ch_Plan", Beside(TreasurerSpot), If(AtLeast(King, AudienceStep, 3)), Hush("CB07-H1"),
            Feels(EmotionalState.Happy));

        Entry(Chancellor, P2, P3, "Ch_Pitch", Beside(BelowStairs), null);
        Entry(Chancellor, P2, P3, "Ch_Complain", Beside(TreasurerSpot), If(Yes(King, PitchDone)), Hush("CB10-H2"),
            Feels(EmotionalState.Sad));
        Entry(Chancellor, P3, P4, "Ch_P3", Beside(TreasurerSpot), null, Hush("CB10-H2"));
        Entry(Chancellor, P4, P5, "Ch_Dance", Beside(TablesRight), null);
    }

    private static void TreasurerDay()
    {
        string[] vents = { "CB10-R1", "CB10-R2", "CB10-R3", "CB10-R4", "CB10-R5" };
        Spec[] Complaint() => new[]
        {
            OnSong(Approved, State(Treasurer, EmotionalState.Angry)),
            Herring(NoMoney, "RH05"), Herring(ChurchMoney, "RH06"),
        };
        // Once the King's "yes" to the Commander reaches her, she says what she really thinks, where she is.
        void Vents(int from, int to, string suffix, string spot) =>
            TalkEntry(Treasurer, from, to, "T_Vents" + suffix, "CB10R", spot, If(Heard(Treasurer, Approved)), null, null, vents,
                autoStarts: true);

        TalkEntry(Treasurer, P1, P2, "T_Plan", "CB07", TreasurerSpot, null, Hush("CB07-H2"), FromChapter(1),
            new[] { "CB07-Q1", "CB07-Q2", "CB07-Q3", "CB07-Q4", "CB07-Q5", "CB07-Q6", "CB07-Q7", "CB07-Q8" },
            cue: Feels(EmotionalState.Happy));

        Vents(P2, P3, "", TreasurerSpot);
        TalkEntry(Treasurer, P2, P3, "T_Pitch", "CB08", BelowStairs, If(No(Commander, Distracted), No(King, PitchDone)),
            Hush("CB08-H1"), FromChapter(1),
            new[] { "CB08-Q1", "CB08-J", "CB08-Q2", "CB08-Q3", "CB08-Q4", "CB08-Q5", "CB08-Q6", "CB08-Q7", "CB08-Q8", "CB08-Q9" });
        TalkEntry(Treasurer, P2, P3, "T_PitchOK", "CB08B", BelowStairs, If(Yes(Commander, Distracted)), Hush("CB08B-H2"), FromChapter(1),
            new[] { "CB08B-Q1", "CB08B-Q2", "CB08B-Q3", "CB08B-Q4", "CB08B-Q5", "CB08B-Q6", "CB08B-Q7" },
            cue: Feels(EmotionalState.Happy));
        TalkEntry(Treasurer, P2, P3, "T_Complain", "CB10", TreasurerSpot, If(Yes(King, PitchDone), NotHeard(Treasurer, Approved)),
            Hush("CB10-H1"), FromChapter(1), new[] { "CB10-Q1", "CB10-Q2", "CB10-Q3", "CB10-Q4", "CB10-J", "CB10-Q6" },
            Complaint(), Feels(EmotionalState.Angry));

        Vents(P3, P4, "_P3", TreasurerSpot);
        // "He'd approve anything you slurred nicely" only fits while the King is still drinking.
        TalkEntry(Treasurer, P3, P4, "T_P3", "CB10_P3", TreasurerSpot, null, Hush("CB10-H1"),
            FromChapter(1).Append(No(Commander, Distracted)).ToArray(), new[] { "CB10-Q5", "CB10-Q6" }, Complaint());

        Vents(P4, P5, "_P4", TablesRight);
        TalkEntry(Treasurer, P4, P5, "T_Dance", "CB10B", TablesRight, null, Hush("CB10B-H1"), FromChapter(1),
            new[] { "CB10B-Q1", "CB10B-Q2" }, new[] { OnSong(Approved, State(Treasurer, EmotionalState.Angry)) });
        TalkEntry(Treasurer, P4, P5, "T_Reform", "SD2", TablesRight, If(Yes(Queen, Confessed), NotHeard(Treasurer, Approved)),
            Hush("SD2-H1"), null, new[] { "SD2-Q1", "SD2-Q2", "SD2-Q3", "SD2-J" });
    }

    private static void InquisitorDay()
    {
        Entry(Inquisitor, P1, P4, "I_Statue", Statue, null, Hush("CK03-H1", "CK03-H2"),
            Talk(Inquisitor, P1, P4, Statue, "CK03", If(InChapter(3)), false, new[] { "CK03-Q1", "CK03-Q2", "CK03-Q3", "CK03-Q4" },
                Set(Devil, PlotKnown)));

        // At the King's door during the dance. After a while the Knight answers it, unless he is out dancing.
        Spec Muttering(string last) => Auto(Role.Default, TimerLines(57f, new[] { "CK05-H1" }, new[] { Get(last).text }), 1);
        Spec Knocks() => Ready(Inquisitor)(Auto(Knight, Pause(52f) + "\n" + Spoken("CK04-1"), 1, AutoSayMode.Reply, ChatterStart.Whenever));
        Spec Doubt() => Talk(Inquisitor, P4, P5, SouthDoor, "CK05", If(InChapter(3)), false,
            new[] { "CK05-Q1", "CK05-Q2", "CK05-Q3", "CK05-Q4" },
            OnSong(OnYourSide, State(Inquisitor, EmotionalState.Neutral)),
            Herring(Forgiveness, "RH12"), Herring(NoMoney, "RH13"), Herring(KingKnows, "RH14"));

        Entry(Inquisitor, P4, P5, "I_Door", SouthDoor, null, Muttering("CK04-2"), Knocks(), Doubt());
        Entry(Inquisitor, P4, P5, "I_DoorOpen", SouthDoor, If(Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)),
            Muttering("SD5-1"));
        Entry(Inquisitor, P4, P5, "I_DoorFree", SouthDoor,
            If(InChapter(3), Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)), Muttering("SD5-1"), Doubt());
        TalkEntry(Inquisitor, P4, P5, "I_Swayed", "CK05R", SouthDoor, If(Heard(Inquisitor, OnYourSide)), null, null,
            new[] { "CK05-R1", "CK05-R2", "CK05-R3" }, autoStarts: true);
    }

    // Emotions and dancing that follow from what has happened, whatever the character is doing.
    private static void Moods()
    {
        Condition[] kingSober = If(Yes(Commander, Distracted));
        Rule(King, P1, End, kingSober, Cue(State(Role.Default, EmotionalState.Neutral, DrunkLevel.Sober)));
        Rule(Priest, P1, P4, If(Yes(Commander, Distracted)), Cue(State(Role.Default, EmotionalState.Happy)));
        Rule(Chancellor, P2, P3, If(Yes(Commander, Distracted)), Cue(State(Role.Default, EmotionalState.Happy)));
        Rule(Inquisitor, P3, P5, null, Cue(State(Role.Default, EmotionalState.Angry)));

        foreach (Role role in new[] { Chancellor, Treasurer })
        {
            Rule(role, P4, P5, If(Yes(Commander, Distracted)), Dances(EmotionalState.Happy));
            Rule(role, P4, P5, If(Yes(Queen, Confessed)), Dances(EmotionalState.Happy));
        }

        // The speech: the music stops, then the room shows how the day ended.
        foreach (Role role in new[] { Queen, Knight, Princess, Duchess, Commander, Priest, Chancellor, Treasurer })
            Rule(role, P5, End, null, Cue(State(Role.Default, activity: Activity.None)));
        foreach (Role role in new[] { King, Queen, Knight, Chancellor, Treasurer, Priest })
        {
            if (role != King)
                Rule(role, P5, End, If(Yes(Queen, Confessed), NotHeard(Inquisitor, OnYourSide)),
                    Cue(State(Role.Default, EmotionalState.Sad)));
            Rule(role, P5, End, If(Yes(Queen, Confessed), Heard(Inquisitor, OnYourSide)),
                Cue(State(Role.Default, EmotionalState.Happy, role == King ? DrunkLevel.Sober : DrunkLevel.NoValue)));
        }
    }
}
