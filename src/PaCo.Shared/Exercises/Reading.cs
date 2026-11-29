namespace PaCo.Shared.Exercises;

/// <summary>
/// Reading comprehension (Deutsch, Klasse 1–4): every exercise is a NEW short story built from a random set of facts
/// (children, place, weather, things, colours, numbers, a problem, a helper, feelings). The questions are asked about
/// exactly these facts, so the program always knows the answer – and a child cannot remember answers from a story it
/// has read before. Level 1–10: longer texts, more questions, later order / why / arithmetic / "not" questions and
/// distractors that do appear in the text.
/// </summary>
public static class ReadingStories
{
    public const string TopicId = "de.lesen.geschichte";

    private sealed record Kid(string Name, bool Girl)
    {
        public string Er => Girl ? "sie" : "er";
        public string Ihm => Girl ? "ihr" : "ihm";
        public string Gen => Name.EndsWith('s') || Name.EndsWith('x') || Name.EndsWith('z') ? Name + "'" : Name + "s";
    }

    /// <summary>Noun with grammatical gender ('m', 'f', 'n').</summary>
    private sealed record Thing(string Word, char G)
    {
        public string Def(bool akk) => (G, akk) switch { ('m', false) => "der", ('m', true) => "den", ('f', _) => "die", _ => "das" };

        /// <summary>"ein roter Ball" / "einen roten Ball" / "eine rote Mütze" / "ein rotes Buch".</summary>
        public string IndefAdj(string adj, bool akk) => (G, akk) switch
        {
            ('m', false) => $"ein {adj}er {Word}",
            ('m', true) => $"einen {adj}en {Word}",
            ('f', _) => $"eine {adj}e {Word}",
            _ => $"ein {adj}es {Word}",
        };

        /// <summary>"der rote Ball" / "den roten Ball" / "die rote Mütze" / "das rote Buch".</summary>
        public string DefAdj(string adj, bool akk) => $"{Def(akk)} {adj}{(G == 'm' && akk ? "en" : "e")} {Word}";
    }

    private sealed record Place(string Where, string WhereTo, string[] Activities, string Collect, string[] Spots);

    private sealed record Helper(string Nom, string Label);

    private static readonly Kid[] Girls = new[] { "Mia", "Emma", "Lina", "Lea", "Sofia", "Hanna", "Ella", "Clara", "Ida", "Mila", "Lotta", "Frieda", "Leni", "Paula", "Zoe", "Aylin", "Amira", "Nele", "Greta", "Marie" }
        .Select(n => new Kid(n, true)).ToArray();

    private static readonly Kid[] Boys = new[] { "Ben", "Paul", "Leon", "Finn", "Noah", "Elias", "Luis", "Felix", "Jonas", "Emil", "Anton", "Karl", "Theo", "Milan", "Yusuf", "Ali", "Tom", "Max", "Jakob", "Moritz" }
        .Select(n => new Kid(n, false)).ToArray();

    private static readonly Place[] Places =
    [
        new("am See", "an den See", ["Enten beobachten", "Steine über das Wasser hüpfen lassen"], "Steine", ["hinter einem Busch", "neben einer Bank", "unter einem Baum"]),
        new("im Park", "in den Park", ["Drachen steigen lassen", "Fußball spielen", "ein Picknick machen"], "Kastanien", ["unter einer Bank", "hinter einem Busch", "neben dem Brunnen"]),
        new("im Wald", "in den Wald", ["eine Hütte aus Ästen bauen", "Spuren von Tieren suchen"], "Tannenzapfen", ["hinter einem dicken Baum", "neben einem großen Stein", "unter einem Farn"]),
        new("am Strand", "an den Strand", ["eine Sandburg bauen", "im Wasser planschen"], "Muscheln", ["neben einem Strandkorb", "hinter einer Düne", "unter einem Sonnenschirm"]),
        new("auf dem Bauernhof", "auf den Bauernhof", ["die Kühe besuchen", "die Ziegen streicheln"], "Eier", ["im Stroh", "neben dem Traktor", "hinter dem Stall"]),
        new("im Garten", "in den Garten", ["ein Beet anlegen", "Erdbeeren pflücken"], "Erdbeeren", ["neben der Gießkanne", "unter der Hecke", "hinter dem Schuppen"]),
        new("auf dem Spielplatz", "auf den Spielplatz", ["schaukeln", "auf das Klettergerüst steigen"], "Kastanien", ["unter der Rutsche", "neben dem Sandkasten", "hinter der Schaukel"]),
        new("im Zoo", "in den Zoo", ["die Pinguine besuchen", "die Elefanten ansehen"], "Federn", ["neben dem Kiosk", "unter einer Bank", "hinter dem Wegweiser"]),
    ];

    private static readonly Thing[] Items =
    [
        new("Rucksack", 'm'), new("Ball", 'm'), new("Eimer", 'm'), new("Kescher", 'm'), new("Regenmantel", 'm'),
        new("Mütze", 'f'), new("Brotdose", 'f'), new("Trinkflasche", 'f'), new("Schaufel", 'f'), new("Decke", 'f'),
        new("Buch", 'n'), new("Fernglas", 'n'), new("Seil", 'n'), new("Handtuch", 'n'), new("Spielzeugauto", 'n'),
    ];

    private static readonly string[] Colors = ["rot", "blau", "grün", "gelb", "braun", "schwarz", "weiß", "grau"];

    private static readonly string[] Weekdays = ["Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"];

    private static readonly (string Sentence, string Label)[] Weather =
    [
        // Mutually exclusive, so exactly one option is right.
        ("Die Sonne scheint hell.", "sonnig"), ("Es ist sehr windig.", "windig"), ("Der Himmel ist grau und voller Wolken.", "bewölkt"),
        ("Es ist neblig.", "neblig"),
    ];

    private static readonly Helper[] Helpers =
    [
        new("die Oma", "die Oma"), new("der Opa", "der Opa"), new("die Mama", "die Mama"), new("der Papa", "der Papa"),
        new("Frau Yilmaz aus dem Nachbarhaus", "Frau Yilmaz"), new("Herr Becker aus dem Nachbarhaus", "Herr Becker"),
        new("die große Schwester", "die große Schwester"), new("der große Bruder", "der große Bruder"),
    ];

    private static readonly string[] DogNames = ["Bello", "Rex", "Wuschel", "Fips", "Balu", "Sammy", "Lucky", "Bruno"];

    private enum Problem { Lost, Rain, Dog }

    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    public static Exercise Generate(int level, int seed)
    {
        level = Levels.Clamp(level);
        var r = new Random(seed);
        var options = level <= 3 ? 3 : 4;

        var all = Girls.Concat(Boys).ToArray();
        var p = r.Pick(all);
        var f = r.Pick(all.Where(k => k.Name != p.Name).ToArray());
        var place = r.Pick(Places);
        var activity = r.Pick(place.Activities);
        var weekday = r.Pick(Weekdays);
        var weather = r.Pick(Weather);
        var age = r.Next(6, 11);
        var item = r.Pick(Items);
        var color = r.Pick(Colors);
        var item2 = r.Pick(Items.Where(i => i.Word != item.Word).ToArray());
        var color2 = r.Pick(Colors.Where(c => c != color).ToArray());
        var dog = level >= 3 && r.Next(2) == 0 && place.WhereTo != "in den Zoo" ? r.Pick(DogNames) : null; // no dogs in the zoo
        var n1 = r.Next(level <= 4 ? 2 : 4, level <= 4 ? 7 : 13);
        var n2 = r.Next(2, 10);
        var helper = r.Pick(Helpers);
        var spot = r.Pick(place.Spots);
        var problem = dog is not null && r.Next(3) == 0 ? Problem.Dog : r.Next(2) == 0 ? Problem.Lost : Problem.Rain;
        var other = r.Pick(all.Where(k => k.Name != p.Name && k.Name != f.Name).ToArray()); // distractor child (level ≥ 7)
        var otherColor = r.Pick(Colors.Where(c => c != color && c != color2).ToArray());
        var feel = r.Pick(new[] { "froh", "glücklich", "erleichtert" });

        var reason = problem switch
        {
            Problem.Lost => $"{p.Er} {item.Def(true)} {item.Word} wiedergefunden hat",
            Problem.Dog => $"{dog} wieder da ist",
            _ => $"{p.Er} trotz des Regens viel Spaß hatte",
        };
        string[] wrongReasons =
        [
            $"{p.Er} ein Eis bekommen hat", "es den ganzen Tag geschneit hat", $"{f.Name} {p.Ihm} ein Geschenk gemacht hat",
            $"{p.Er} morgen Geburtstag hat", $"{p.Er} ein neues Fahrrad bekommen hat",
        ];

        // ----- text -----
        var s = new List<string>();
        if (level >= 2) s.Add($"{p.Name} ist {age} Jahre alt.");
        s.Add(level >= 2 ? $"Am {weekday} geht {p.Name} mit {f.Name} {place.WhereTo}." : $"{p.Name} geht mit {f.Name} {place.WhereTo}.");
        if (dog is not null) s.Add($"{p.Gen} Hund {dog} kommt auch mit.");
        if (level >= 3) s.Add(weather.Sentence);
        s.Add($"{p.Name} nimmt {item.IndefAdj(color, akk: true)} mit.");
        if (level >= 8) s.Add($"Außerdem packt {p.Er} {item2.IndefAdj(color2, akk: true)} ein.");
        s.Add($"{Cap(place.Where)} wollen die beiden {activity}.");
        if (level >= 7)
        {
            s.Add($"Am Weg steht ein {otherColor}er Eiswagen.");
            s.Add($"Dort spielt auch {(other.Girl ? "ein Mädchen" : "ein Junge")} namens {other.Name}.");
        }
        if (level >= 3) s.Add($"{p.Name} sammelt {n1} {place.Collect}.");
        if (level >= 6) s.Add($"{f.Name} findet {n2} {place.Collect}.");
        if (level >= 4)
        {
            switch (problem)
            {
                case Problem.Lost:
                    s.Add($"Auf einmal merkt {p.Name}, dass {item.DefAdj(color, akk: false)} weg ist.");
                    s.Add($"{p.Name} ist traurig.");
                    s.Add($"Da kommt {helper.Nom} vorbei und hilft beim Suchen.");
                    s.Add($"Endlich finden sie {item.Def(true)} {item.Word} {spot}.");
                    break;
                case Problem.Dog:
                    s.Add($"Auf einmal läuft {dog} weg, denn er hat ein Eichhörnchen gesehen.");
                    s.Add($"{p.Name} ruft laut, aber {dog} kommt nicht zurück.");
                    s.Add($"Da kommt {helper.Nom} vorbei und hilft beim Suchen.");
                    s.Add($"Endlich finden sie {dog} {spot}.");
                    break;
                default:
                    s.Add("Plötzlich fängt es an zu regnen.");
                    s.Add($"{p.Name} friert.");
                    s.Add($"Da kommt {helper.Nom} vorbei und hat einen großen Regenschirm dabei.");
                    s.Add("Unter dem Schirm bleiben alle trocken.");
                    break;
            }
        }
        if (level >= 5) s.Add($"Am Abend ist {p.Name} sehr {feel}, weil {reason}.");

        // ----- questions -----
        var q = new List<Question>();
        var names = all.Select(k => k.Name).Where(n => n != p.Name && n != f.Name).ToList();
        q.Add(level >= 7
            ? ChoiceWith(r, $"Mit wem geht {p.Name} {place.WhereTo}?", f.Name, other.Name, names, options, "wer")
            : Gen.Choice(r, $"Mit wem geht {p.Name} {place.WhereTo}?", f.Name, names, options, "wer"));
        q.Add(Gen.Choice(r, "Wohin gehen die Kinder?", Cap(place.WhereTo), Places.Where(x => x != place).Select(x => Cap(x.WhereTo)), options, "wo"));
        if (level >= 2)
        {
            q.Add(Gen.Choice(r, $"An welchem Tag geht {p.Name} {place.WhereTo}?", $"am {weekday}", Weekdays.Where(d => d != weekday).Select(d => $"am {d}"), options, "wann"));
            q.Add(level >= 8
                ? ChoiceWith(r, $"Welche Farbe hat {item.Def(false)} {item.Word}, {item.Def(true)} {p.Name} mitnimmt?", color, color2, Colors, options, "farbe")
                : level >= 7
                    ? ChoiceWith(r, $"Welche Farbe hat {item.Def(false)} {item.Word}?", color, otherColor, Colors, options, "farbe")
                    : Gen.Choice(r, $"Welche Farbe hat {item.Def(false)} {item.Word}?", color, Colors, options, "farbe"));
        }
        if (level >= 3)
        {
            q.Add(Gen.Choice(r, "Wie ist das Wetter am Anfang der Geschichte?", weather.Label, Weather.Select(w => w.Label), options, "wetter"));
            q.Add(Gen.Number($"Wie viele {place.Collect} sammelt {p.Name}?", n1, "zahl"));
        }
        if (level >= 4)
        {
            q.Add(Gen.Choice(r, $"Wer hilft {p.Name}?", Cap(helper.Label), Helpers.Where(h => h != helper).Select(h => Cap(h.Label)), options, "wer"));
            q.Add(TrueFalse(r, p, f, place, item, color, n1, level));
        }
        if (level >= 5)
        {
            q.Add(Gen.Choice(r, $"Warum ist {p.Name} am Abend {feel}?", "Weil " + reason + ".", wrongReasons.Select(w => "Weil " + w + "."), options, "warum"));
            q.Add(Sequence(r, p, place, item, dog, problem, helper, feel, options));
        }
        if (level >= 6) q.Add(Gen.Number($"Wie viele {place.Collect} haben {p.Name} und {f.Name} zusammen?", n1 + n2, "rechnen"));
        if (level >= 8)
        {
            var notTaken = r.Pick(Items.Where(i => i != item && i != item2).ToArray());
            q.Add(new Question
            {
                Prompt = $"Was nimmt {p.Name} NICHT mit?", Kind = AnswerKind.Choice, Answer = notTaken.Word,
                Options = r.Shuffled(new[] { item.Word, item2.Word, notTaken.Word }), Skill = "nicht",
            });
        }

        var count = level switch { <= 2 => 2 + (level - 1), <= 5 => 4, <= 8 => 5, _ => 6 };
        // Keep the order of the text (easier to follow), but drop some if there are more than needed.
        var keep = r.PickDistinct(Enumerable.Range(0, q.Count).ToList(), Math.Min(count, q.Count)).Order().Select(i => q[i]).ToList();

        return new Exercise
        {
            TopicId = TopicId, Level = level, Seed = seed,
            Title = $"{p.Name} {place.Where}",
            Instruction = "Lies die Geschichte genau. Beantworte dann die Fragen.",
            Passage = string.Join(" ", s),
            Questions = keep,
        };
    }

    /// <summary>Choice with one distractor that also appears in the text (harder levels).</summary>
    private static Question ChoiceWith(Random r, string prompt, string answer, string hard, IEnumerable<string> pool, int options, string skill)
    {
        var rest = r.PickDistinct(pool.Where(x => x != answer && x != hard).Distinct().ToList(), options - 2);
        return new Question { Prompt = prompt, Kind = AnswerKind.Choice, Answer = answer, Options = r.Shuffled(rest.Append(hard).Append(answer)), Skill = skill };
    }

    private static Question TrueFalse(Random r, Kid p, Kid f, Place place, Thing item, string color, int n1, int level)
    {
        var truth = r.Next(2) == 0;
        var wrongColor = r.Pick(Colors.Where(c => c != color).ToArray());
        var statement = r.Next(level >= 6 ? 3 : 2) switch
        {
            0 => truth ? $"{p.Name} nimmt {item.IndefAdj(color, true)} mit." : $"{p.Name} nimmt {item.IndefAdj(wrongColor, true)} mit.",
            1 => truth ? $"{p.Name} und {f.Name} gehen {place.WhereTo}." : $"{p.Name} und {f.Name} gehen {r.Pick(Places.Where(x => x != place).ToArray()).WhereTo}.",
            _ => truth ? $"{p.Name} sammelt {n1} {place.Collect}." : $"{p.Name} sammelt {n1 + r.Next(1, 4)} {place.Collect}.",
        };
        return new Question { Prompt = $"Stimmt das? „{statement}“", Kind = AnswerKind.Choice, Answer = truth ? "richtig" : "falsch", Options = ["richtig", "falsch"], Skill = "richtig-falsch" };
    }

    private static Question Sequence(Random r, Kid p, Place place, Thing item, string? dog, Problem problem, Helper helper, string feel, int options)
    {
        // Events in the order of the story; the question asks for the earliest of the offered ones.
        var events = new List<string> { $"{p.Name} sammelt {place.Collect}." };
        events.AddRange(problem switch
        {
            Problem.Lost => new[] { $"{Cap(item.Def(false))} {item.Word} ist weg.", $"Sie finden {item.Def(true)} {item.Word}." },
            Problem.Dog => new[] { $"{dog} läuft weg.", $"Sie finden {dog}." },
            _ => new[] { "Es fängt an zu regnen.", $"{Cap(helper.Label)} kommt mit einem Regenschirm." },
        });
        events.Add($"{p.Name} ist am Abend {feel}.");
        // A random selection of three events (kept in story order) – sometimes "first", sometimes "last".
        var offered = r.PickDistinct(Enumerable.Range(0, events.Count).ToList(), Math.Min(options - 1, events.Count)).Order().Select(i => events[i]).ToList();
        var first = r.Next(2) == 0;
        return new Question
        {
            Prompt = first ? "Was passiert zuerst?" : "Was passiert zuletzt?", Kind = AnswerKind.Choice,
            Answer = first ? offered[0] : offered[^1], Options = r.Shuffled(offered), Skill = "reihenfolge",
        };
    }
}
