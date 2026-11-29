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
        // Harder levels: closer distractors (from the text) and finally typed answers – not just more text.
        var options = level <= 2 ? 3 : 4;
        var typed = level >= 9;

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
        var n1 = r.Next(2, 13);
        var n2 = r.Next(2, 13);
        var helper = r.Pick(Helpers);
        var spot = r.Pick(place.Spots);
        var problem = dog is not null && r.Next(3) == 0 ? Problem.Dog : r.Next(2) == 0 ? Problem.Lost : Problem.Rain;
        var other = r.Pick(all.Where(k => k.Name != p.Name && k.Name != f.Name).ToArray()); // a second child in the text (level ≥ 7)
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

        // ----- text: grows only until level 7 (that is where the extra details come in), then stays the same -----
        var hasAge = level >= 2;
        var hasCount = level >= 3;
        var hasProblem = level >= 4;
        var hasSecondCount = level >= 5;
        var hasDetails = level >= 7;
        var s = new List<string>();
        if (hasAge) s.Add($"{p.Name} ist {age} Jahre alt.");
        s.Add(level >= 2 ? $"Am {weekday} geht {p.Name} mit {f.Name} {place.WhereTo}." : $"{p.Name} geht mit {f.Name} {place.WhereTo}.");
        if (dog is not null) s.Add($"{p.Gen} Hund {dog} kommt auch mit.");
        if (level >= 3) s.Add(weather.Sentence);
        s.Add($"{p.Name} nimmt {item.IndefAdj(color, akk: true)} mit.");
        if (hasDetails) s.Add($"Außerdem packt {p.Er} {item2.IndefAdj(color2, akk: true)} ein.");
        s.Add($"{Cap(place.Where)} wollen die beiden {activity}.");
        if (hasDetails)
        {
            s.Add($"Am Weg steht ein {otherColor}er Eiswagen.");
            s.Add($"Dort spielt auch {(other.Girl ? "ein Mädchen" : "ein Junge")} namens {other.Name}.");
        }
        if (hasCount) s.Add($"{p.Name} sammelt {n1} {place.Collect}.");
        if (hasSecondCount) s.Add($"{f.Name} findet {n2} {place.Collect}.");
        if (hasProblem)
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
                    s.Add($"Unter dem Schirm warten sie {spot}, bis der Regen aufhört.");
                    break;
            }
        }
        if (level >= 5) s.Add($"Am Abend ist {p.Name} sehr {feel}, weil {reason}.");

        // ----- questions, by how precise a detail they ask for (tier 1 = main facts … 5 = small details) -----
        var names = all.Select(k => k.Name).Where(n => n != p.Name && n != f.Name).ToList();
        var c = new List<(int Tier, Question Q)>();
        void Add(int tier, Question q) => c.Add((tier, q));

        // Tier 1: main facts.
        Add(1, typed ? Typed($"Mit wem geht {p.Name} {place.WhereTo}? Schreibe den Namen.", f.Name, "wer")
            : hasDetails ? ChoiceWith(r, $"Mit wem geht {p.Name} {place.WhereTo}?", f.Name, other.Name, names, options, "wer")
            : Gen.Choice(r, $"Mit wem geht {p.Name} {place.WhereTo}?", f.Name, names, options, "wer"));
        Add(1, Gen.Choice(r, "Wohin gehen die Kinder?", Cap(place.WhereTo), Places.Where(x => x != place).Select(x => Cap(x.WhereTo)), options, "wo"));
        Add(1, Gen.Choice(r, $"Was wollen die beiden {place.Where} machen?", Cap(activity), Places.SelectMany(x => x.Activities).Where(a => a != activity).Select(Cap), options, "was"));
        // Tier 2: details named once.
        if (level >= 2)
        {
            Add(2, Gen.Choice(r, $"An welchem Tag geht {p.Name} {place.WhereTo}?", $"am {weekday}", Weekdays.Where(d => d != weekday).Select(d => $"am {d}"), options, "wann"));
            Add(2, Gen.Number($"Wie alt ist {p.Name}?", age, "alter"));
            Add(2, hasDetails
                ? ChoiceWith(r, $"Welche Farbe hat {item.Def(false)} {item.Word}?", color, color2, Colors, options, "farbe")
                : Gen.Choice(r, $"Welche Farbe hat {item.Def(false)} {item.Word}?", color, Colors, options, "farbe"));
        }
        // Tier 3.
        if (level >= 3)
        {
            Add(3, Gen.Choice(r, "Wie ist das Wetter am Anfang der Geschichte?", weather.Label, Weather.Select(w => w.Label), options, "wetter"));
            Add(3, Gen.Number($"Wie viele {place.Collect} sammelt {p.Name}?", n1, "zahl"));
            if (dog is not null)
                Add(3, typed ? Typed($"Wie heißt {p.Gen} Hund? Schreibe den Namen.", dog, "name") : Gen.Choice(r, $"Wie heißt {p.Gen} Hund?", dog, DogNames, options, "name"));
        }
        if (hasProblem)
        {
            Add(3, Gen.Choice(r, $"Wer hilft {p.Name}?", Cap(helper.Label), Helpers.Where(h => h != helper).Select(h => Cap(h.Label)), options, "wer"));
            Add(3, TrueFalse(r, level, p, f, place, item, color, n1, item2, color2, n2, hasDetails));
        }
        // Tier 4: who did what, where exactly, why, order.
        if (hasSecondCount)
        {
            // The other child's number is in the text – the classic mix-up.
            Add(4, Gen.Number($"Wie viele {place.Collect} findet {f.Name}?", n2, "zuordnung"));
            Add(4, Gen.Choice(r, $"Wer hat mehr {place.Collect}?", n1 > n2 ? p.Name : n2 > n1 ? f.Name : "beide gleich viele",
                new[] { p.Name, f.Name, "beide gleich viele" }, 3, "vergleich"));
            Add(4, Gen.Choice(r, $"Wo genau {(problem == Problem.Rain ? "warten sie unter dem Schirm" : problem == Problem.Dog ? $"finden sie {dog}" : $"finden sie {item.Def(true)} {item.Word}")}?",
                Cap(spot), place.Spots.Where(x => x != spot).Concat(Places.SelectMany(x => x.Spots)).Distinct().Select(Cap), options, "wo-genau"));
            Add(4, Gen.Choice(r, $"Warum ist {p.Name} am Abend {feel}?", "Weil " + reason + ".", wrongReasons.Select(w => "Weil " + w + "."), options, "warum"));
            Add(4, Sequence(r, p, place, item, dog, problem, helper, feel, options));
        }
        // Tier 5: small details, mix-ups between similar facts, "how many more", "not".
        if (hasDetails)
        {
            Add(5, ChoiceWith(r, $"Welche Farbe hat {item2.Def(false)} {item2.Word}?", color2, color, Colors, options, "farbe2"));
            Add(5, ChoiceWith(r, "Welche Farbe hat der Eiswagen?", otherColor, color, Colors, options, "nebendetail"));
            Add(5, typed ? Typed("Wie heißt das andere Kind, das dort spielt? Schreibe den Namen.", other.Name, "nebendetail")
                : ChoiceWith(r, "Wie heißt das andere Kind, das dort spielt?", other.Name, f.Name, names.Where(n => n != other.Name), options, "nebendetail"));
            Add(5, Gen.Number($"Wie viele {place.Collect} haben {p.Name} und {f.Name} zusammen?", n1 + n2, "rechnen"));
            if (n1 != n2)
                Add(5, Gen.Number($"Wie viele {place.Collect} hat {(n1 > n2 ? p.Name : f.Name)} mehr als {(n1 > n2 ? f.Name : p.Name)}?", Math.Abs(n1 - n2), "unterschied"));
            if (level >= 8)
            {
                var notTaken = r.Pick(Items.Where(i => i != item && i != item2).ToArray());
                Add(5, new Question
                {
                    Prompt = $"Was nimmt {p.Name} NICHT mit?", Kind = AnswerKind.Choice, Answer = notTaken.Word,
                    Options = r.Shuffled(new[] { item.Word, item2.Word, notTaken.Word }), Skill = "nicht",
                });
            }
        }

        // ----- choose: mostly from the two highest tiers this level allows -----
        var top = level switch { 1 => 1, 2 => 2, <= 4 => 3, <= 6 => 4, _ => 5 };
        var count = level switch { 1 => 2, 2 => 3, <= 5 => 4, <= 7 => 5, _ => 6 };
        var hard = r.Shuffled(c.Where(x => x.Tier >= top - 1)).ToList();
        var easy = r.Shuffled(c.Where(x => x.Tier < top - 1)).ToList();
        var takeHard = Math.Min(hard.Count, level <= 2 ? count : (int)Math.Ceiling(count * 0.75));
        var picked = hard.Take(takeHard).Concat(easy).Concat(hard.Skip(takeHard)).Take(count)
            .Select(x => x.Q).ToList();
        // Ask in the order the facts appear in the story (index in the candidate list follows the text).
        var keep = picked.OrderBy(q => c.FindIndex(x => ReferenceEquals(x.Q, q))).ToList();

        return new Exercise
        {
            TopicId = TopicId, Level = level, Seed = seed,
            Title = $"{p.Name} {place.Where}",
            Instruction = typed ? "Lies die Geschichte genau. Beantworte dann die Fragen – manche Antworten musst du selbst schreiben."
                : "Lies die Geschichte genau. Beantworte dann die Fragen.",
            Passage = string.Join(" ", s),
            Questions = keep,
        };
    }

    private static Question Typed(string prompt, string answer, string skill) =>
        new() { Prompt = prompt, Kind = AnswerKind.Text, Answer = answer, Skill = skill };

    /// <summary>
    /// True/false. On higher levels the false statements swap details that are both in the text (the other child's
    /// number, the colour of the other thing) – only careful readers notice.
    /// </summary>
    private static Question TrueFalse(Random r, int level, Kid p, Kid f, Place place, Thing item, string color, int n1, Thing item2, string color2, int n2, bool details)
    {
        var truth = r.Next(2) == 0;
        var subtle = details && n1 != n2 && level >= 8;
        var wrongColor = subtle ? color2 : r.Pick(Colors.Where(x => x != color).ToArray());
        var wrongCount = subtle ? n2 : n1 + r.Next(1, 4);
        var statement = r.Next(3) switch
        {
            0 => truth ? $"{p.Name} nimmt {item.IndefAdj(color, true)} mit." : $"{p.Name} nimmt {item.IndefAdj(wrongColor, true)} mit.",
            1 when !subtle => truth ? $"{p.Name} und {f.Name} gehen {place.WhereTo}." : $"{p.Name} und {f.Name} gehen {r.Pick(Places.Where(x => x != place).ToArray()).WhereTo}.",
            _ => truth ? $"{p.Name} sammelt {n1} {place.Collect}." : $"{p.Name} sammelt {wrongCount} {place.Collect}.",
        };
        return new Question { Prompt = $"Stimmt das? „{statement}“", Kind = AnswerKind.Choice, Answer = truth ? "richtig" : "falsch", Options = ["richtig", "falsch"], Skill = subtle ? "richtig-falsch-genau" : "richtig-falsch" };
    }

    /// <summary>Choice with one distractor that also appears in the text (harder levels).</summary>
    private static Question ChoiceWith(Random r, string prompt, string answer, string hard, IEnumerable<string> pool, int options, string skill)
    {
        var rest = r.PickDistinct(pool.Where(x => x != answer && x != hard).Distinct().ToList(), options - 2);
        return new Question { Prompt = prompt, Kind = AnswerKind.Choice, Answer = answer, Options = r.Shuffled(rest.Append(hard).Append(answer)), Skill = skill };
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
