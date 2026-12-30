using NoGamingLog.Core;

namespace NoGamingLog.Tests;

public class UrlCleanerTests
{
    [Theory]
    [InlineData(
        "https://forum.nintendo-online.de/t/welches-spiel-habt-ihr-als-letztes-durchgezockt-und-wie-gefiel-es-euch/24207/5821?u=nutzer",
        "https://forum.nintendo-online.de/t//24207/5821")]
    [InlineData(
        "https://forum.nintendo-online.de/t/gaming-log-2026/453112/67?u=nutzer",
        "https://forum.nintendo-online.de/t//453112/67")]
    [InlineData(
        "https://forum.nintendo-online.de/t/ein-spiel/12345?u=nutzer",
        "https://forum.nintendo-online.de/t//12345")]
    [InlineData("https://forum.nintendo-online.de/t//24207/5821", "https://forum.nintendo-online.de/t//24207/5821")]
    [InlineData("https://example.org/seite?x=1#frag", "https://example.org/seite")]
    [InlineData("  ", "")]
    public void Clean(string input, string expected) => Assert.Equal(expected, ForumUrlCleaner.Clean(input));

    [Fact]
    public void GameLinkIsCleanedOnSet()
    {
        var g = new Game { Link = "https://forum.nintendo-online.de/t/x/1/2?u=nutzer" };
        Assert.Equal("https://forum.nintendo-online.de/t//1/2", g.Link);
    }
}

public class ParserWriterTests
{
    const string Sample = """
        Legende:
        :play_button: Update oder Neu

        ---

        ## Mobile
        * :play_button: Pictonico -> Level 18 in Set 1
        * :play_button: Pokémon Trading Card Game Pocket
        [details="Details anzeigen"]
        > | Status | Booster Pack |
        > |----|----|
        > | :chequered_flag: | Mega-Aufstieg |
        [/details]

        ---

        ## Nintendo Switch
        * :chequered_flag: [Hyrule Warriors](https://forum.nintendo-online.de/t/welches-spiel/24207/5814)
        * :play_button::stop_sign: Moventure → Gut, aber -> nicht ganz
        * My Wife Threw Out My Card Collection :star:
        * Pokémon Blattgrüne Edition

        ## Außerdem
        Wir haben **R.E.P.O.** gespielt.
        """;

    [Fact]
    public void ParsesStatusLinkAndMultilineComment()
    {
        var doc = ForumPostParser.Parse(Sample);

        Assert.Equal(["Mobile", "Nintendo Switch"], doc.Platforms.Select(p => p.Name));

        var pictonico = doc.Platforms[0].Games[0];
        Assert.True(pictonico.Played);
        Assert.Equal("Pictonico", pictonico.Name);
        Assert.Equal("Level 18 in Set 1", pictonico.Comment);

        var tcg = doc.Platforms[0].Games[1];
        Assert.Equal(5, tcg.Comment.Split('\n').Length);
        Assert.StartsWith("[details=", tcg.Comment);
        Assert.EndsWith("[/details]", tcg.Comment);
        Assert.Contains("> | Status | Booster Pack |", tcg.Comment);

        var hyrule = doc.Platforms[1].Games[0];
        Assert.True(hyrule.Completed);
        Assert.False(hyrule.Played);
        Assert.Equal("Hyrule Warriors", hyrule.Name);
        Assert.Equal("https://forum.nintendo-online.de/t//24207/5814", hyrule.Link);

        var moventure = doc.Platforms[1].Games[1];
        Assert.True(moventure.Played && moventure.Aborted);
        Assert.Equal("Gut, aber -> nicht ganz", moventure.Comment);

        Assert.Equal("My Wife Threw Out My Card Collection :star:", doc.Platforms[1].Games[2].Name);
        Assert.Equal("Wir haben **R.E.P.O.** gespielt.", doc.Other);
    }

    [Fact]
    public void WriterSortsGamesAndSkipsEmptyPlatforms()
    {
        var doc = new LogDocument();
        doc.Platforms.Add(new Platform { Name = "Leer" });
        var pc = new Platform { Name = "PC" };
        pc.Games.Add(new Game { Name = "Windswept" });
        pc.Games.Add(new Game { Name = "the Berlin Apartment", Completed = true, Played = true });
        pc.Games.Add(new Game { Name = "Crime Scene Cleaner", Comment = "Super" });
        doc.Platforms.Add(pc);

        var text = ForumPostWriter.Write(doc);

        Assert.DoesNotContain("Leer", text);
        var crime = text.IndexOf("Crime Scene Cleaner", StringComparison.Ordinal);
        var berlin = text.IndexOf("the Berlin Apartment", StringComparison.Ordinal);
        var wind = text.IndexOf("Windswept", StringComparison.Ordinal);
        Assert.True(crime < berlin && berlin < wind);
        Assert.Contains("* :play_button::chequered_flag: the Berlin Apartment\n", text);
        Assert.Contains("* Crime Scene Cleaner → Super\n", text);
    }

    [Fact]
    public void RoundTripKeepsContent()
    {
        var first = ForumPostParser.Parse(Sample);
        var second = ForumPostParser.Parse(ForumPostWriter.Write(first));

        Assert.Equal(
            first.Platforms.Select(p => (p.Name, p.Games.OrderBy(g => g.Name, StringComparer.InvariantCultureIgnoreCase)
                .Select(g => (g.Name, g.Link, g.Comment, g.Played, g.Completed, g.Aborted)).ToList())),
            second.Platforms.Select(p => (p.Name, p.Games.Select(g => (g.Name, g.Link, g.Comment, g.Played, g.Completed, g.Aborted)).ToList())));
        Assert.Equal(first.Other, second.Other);
    }

    [Fact]
    public void DetailsBlockInCommentStartsOnNextLineWithoutArrow()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "Mobile" };
        p.Games.Add(new Game { Name = "TCG", Played = true, Comment = "[details=\"Details anzeigen\"]\n> | A | B |\n> | 1 | 2 |\n[/details]" });
        doc.Platforms.Add(p);

        var text = ForumPostWriter.Write(doc);

        Assert.Contains("* :play_button: TCG\n[details=\"Details anzeigen\"]\n> | A | B |\n> | 1 | 2 |\n[/details]\n", text);
        Assert.DoesNotContain("→", text);
    }

    [Fact]
    public void PreviewResolvesIconsAndTables()
    {
        var md = ForumMarkdown.ForPreview(
            "* :play_button::chequered_flag: Spiel :star:\n[details=\"Details anzeigen\"]\n> | A | B |\n> |--|--|\n> | 1 | 2 |\n[/details]\n* :stop_sign: Zwei");

        Assert.Contains("▶🏁 Spiel ⭐", md);
        Assert.Contains("🛑 Zwei", md);
        Assert.DoesNotContain(":play_button:", md);
        Assert.DoesNotContain("[details", md);
        Assert.Contains("\n\n| A | B |\n|--|--|\n| 1 | 2 |\n\n* ", md); // Tabelle als eigener Block
    }
}

public class YearAndCommentTests
{
    [Fact]
    public void NextYearKeepsOnlyOpenGamesAndClearsUnlockedComments()
    {
        var doc = new LogDocument { Other = "Freitext" };
        var pc = new Platform { Name = "PC" };
        pc.Games.Add(new Game { Name = "Fertig", Completed = true, Played = true, CommentLocked = true, Comment = "egal" });
        pc.Games.Add(new Game { Name = "Abgebrochen", Aborted = true });
        pc.Games.Add(new Game { Name = "Offen", Played = true, Comment = "Welt 3", Link = "https://forum.nintendo-online.de/t/x/1/2" });
        pc.Games.Add(new Game { Name = "TCG", CommentLocked = true, Comment = "[details=\"Details anzeigen\"]\n> | A |\n[/details]" });
        doc.Platforms.Add(pc);
        doc.Platforms.Add(new Platform { Name = "Leer" });

        var next = doc.CreateNextYear();

        Assert.Equal(["PC", "Leer"], next.Platforms.Select(p => p.Name));
        Assert.Equal(["Offen", "TCG"], next.Platforms[0].Games.Select(g => g.Name));
        var offen = next.Platforms[0].Games[0];
        Assert.False(offen.Played);
        Assert.Equal("", offen.Comment);
        Assert.False(offen.CommentLocked);
        Assert.Equal("https://forum.nintendo-online.de/t//1/2", offen.Link);
        var tcg = next.Platforms[0].Games[1];
        Assert.True(tcg.CommentLocked);
        Assert.StartsWith("[details=", tcg.Comment);
        Assert.Equal("", next.Other);
        Assert.True(doc.Platforms[0].Games[2].Played); // Original unverändert
        Assert.Equal("Welt 3", doc.Platforms[0].Games[2].Comment);
    }

    [Fact]
    public void NewMonthResetsPlayedAndClearsUnlockedComments()
    {
        var doc = new LogDocument { Other = "bleibt" };
        var pc = new Platform { Name = "PC" };
        pc.Games.Add(new Game { Name = "A", Played = true, Completed = true, Comment = "weg" });
        pc.Games.Add(new Game { Name = "B", Played = true, CommentLocked = true, Comment = "bleibt" });
        doc.Platforms.Add(pc);

        doc.StartNewMonth();

        var (a, b) = (pc.Games[0], pc.Games[1]);
        Assert.False(a.Played);
        Assert.True(a.Completed);
        Assert.Equal("", a.Comment);
        Assert.False(b.Played);
        Assert.Equal("bleibt", b.Comment);
        Assert.Equal("bleibt", doc.Other);
    }

    [Fact]
    public void MultilineCommentSurvivesWriteAndParse()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "PC" };
        p.Games.Add(new Game { Name = "A", Comment = "Zeile eins\nZeile **zwei**" });
        p.Games.Add(new Game { Name = "B" });
        doc.Platforms.Add(p);

        var text = ForumPostWriter.Write(doc);
        var parsed = ForumPostParser.Parse(text);

        Assert.Contains("* A → Zeile eins\nZeile **zwei**\n", text);
        Assert.Equal("Zeile eins\nZeile **zwei**", parsed.Platforms[0].Games.Single(g => g.Name == "A").Comment);
        Assert.Equal("", parsed.Platforms[0].Games.Single(g => g.Name == "B").Comment);
    }

    [Fact]
    public void ListsArchivesNewestFirstWithLabel()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogaminglog-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LogStore(dir);
            Assert.Empty(store.ListArchives());

            var doc = new LogDocument();
            store.Archive(doc, new DateTime(2026, 11, 1, 9, 0, 0), "neuer-monat");
            store.Archive(doc, new DateTime(2026, 12, 1, 9, 0, 0));

            var list = store.ListArchives();

            Assert.Equal(2, list.Count);
            Assert.Equal(new DateTime(2026, 12, 1, 9, 0, 0), list[0].Timestamp);
            Assert.Null(list[0].Label);
            Assert.Equal("neuer-monat", list[1].Label);
            Assert.Equal("01.11.2026 09:00 – neuer monat", list[1].ToString());
            Assert.NotNull(LogStore.LoadFile(list[0].Path));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}

public class StoreTests
{
    [Fact]
    public void DataDirectoryIsFoundOnlyForThisRepo()
    {
        var root = Path.Combine(Path.GetTempPath(), "nogaminglog-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var own = Path.Combine(root, "own", "bin", "net11.0");
            var foreign = Path.Combine(root, "foreign", "tools", "NoGamingLog");
            Directory.CreateDirectory(own);
            Directory.CreateDirectory(foreign);
            File.WriteAllText(Path.Combine(root, "own", "NoGamingLog.slnx"), "");
            Directory.CreateDirectory(Path.Combine(root, "foreign", ".git"));
            File.WriteAllText(Path.Combine(root, "foreign", "Other.slnx"), "");

            Assert.Equal(Path.Combine(root, "own", "data"), LogStore.ResolveDataDirectory(own));

            var fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoGamingLog");
            Assert.Equal(fallback, LogStore.ResolveDataDirectory(foreign));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void SaveLoadAndArchiveRoundTrip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogaminglog-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LogStore(dir);
            Assert.NotEmpty(store.Load().Platforms); // Standard-Plattformen

            var doc = new LogDocument { Other = "Ümläute ✓" };
            var p = new Platform { Name = "PC" };
            p.Games.Add(new Game { Name = "Spiel", Link = "https://forum.nintendo-online.de/t/x/1/2?u=a", Played = true, CommentLocked = true, Comment = "a\nb" });
            doc.Platforms.Add(p);

            store.Save(doc);
            var loaded = store.Load();
            var g = loaded.Platforms.Single().Games.Single();

            Assert.Equal("Ümläute ✓", loaded.Other);
            Assert.Equal("https://forum.nintendo-online.de/t//1/2", g.Link);
            Assert.True(g.Played);
            Assert.Equal("a\nb", g.Comment);
            Assert.True(g.CommentLocked);
            var json = File.ReadAllText(store.FilePath);
            Assert.Contains("Ümläute", json); // nicht \u-escaped
            Assert.DoesNotContain("\"Details\"", json); // Altfeld wird nie geschrieben

            var archive = store.Archive(doc, new DateTime(2026, 12, 4, 10, 0, 0));
            Assert.True(File.Exists(archive));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void LegacyDetailsFieldIsMergedIntoComment()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogaminglog-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "alt.json");
            File.WriteAllText(file, """
                { "Platforms": [ { "Name": "Mobile", "Games": [
                    { "Name": "TCG", "Link": "", "Comment": "Kurz", "Details": "| A | B |\n| 1 | 2 |", "Played": true, "Completed": false, "Aborted": false },
                    { "Name": "Nur Tabelle", "Comment": "", "Details": "| X |" }
                ] } ], "Other": "" }
                """);

            var doc = LogStore.LoadFile(file);
            var games = doc.Platforms.Single().Games;

            Assert.Equal("Kurz\n[details=\"Details anzeigen\"]\n> | A | B |\n> | 1 | 2 |\n[/details]", games[0].Comment);
            Assert.Equal("[details=\"Details anzeigen\"]\n> | X |\n[/details]", games[1].Comment);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void ChangedFiresForNestedEdits()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "PC" };
        doc.Platforms.Add(p);
        doc.Attach();
        var count = 0;
        doc.Changed += (_, _) => count++;

        var g = new Game { Name = "X" };
        p.Games.Add(g);
        g.Played = true;
        p.Name = "PC2";
        doc.Other = "x";

        Assert.Equal(4, count);
    }
}

public class ExtraFieldTests
{
    [Theory]
    [InlineData("trophy", ":trophy:")]
    [InlineData(":Trophy:", ":trophy:")]
    [InlineData("  :counterclockwise_arrows_button: ", ":counterclockwise_arrows_button:")]
    [InlineData("+1", ":+1:")]
    [InlineData("", null)]
    [InlineData("zwei worte", null)]
    [InlineData(":a:b:", null)]
    public void NormalizeCode(string input, string? expected) => Assert.Equal(expected, ExtraField.NormalizeCode(input));

    [Fact]
    public void BuiltInCodesAreReserved()
    {
        Assert.True(ExtraField.IsReserved(":play_button:"));
        Assert.False(ExtraField.IsReserved(":trophy:"));
    }

    [Fact]
    public void ParserKeepsUnknownStatusCodesAsExtras()
    {
        var doc = ForumPostParser.Parse("## Switch 2\n* :trophy::play_button: Metroid Prime 4\n* :white_check_mark: Zelda → gut\n* Ohne");

        var games = doc.Platforms.Single().Games;
        Assert.Equal("Metroid Prime 4", games[0].Name);
        Assert.True(games[0].Played);
        Assert.Equal([":trophy:"], games[0].Extras);
        Assert.Equal("Zelda", games[1].Name);
        Assert.Equal([":white_check_mark:"], games[1].Extras);
        Assert.Equal("gut", games[1].Comment);
        Assert.Empty(games[2].Extras);
    }

    [Fact]
    public void WriterOrdersExtrasByConfigAndAfterBuiltInStatus()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "PC" };
        p.Games.Add(new Game { Name = "A", Played = true, Completed = true, Extras = [":b:", ":unbekannt:", ":a:"] });
        doc.Platforms.Add(p);
        List<ExtraField> config = [new() { Label = "A", Code = ":a:" }, new() { Label = "B", Code = ":b:" }];

        var text = ForumPostWriter.Write(doc, config);

        Assert.Contains("* :play_button::chequered_flag::a::b::unbekannt: A\n", text);
    }

    [Fact]
    public void SetExtraTogglesAndNotifies()
    {
        var g = new Game();
        var changes = 0;
        g.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Game.Extras)) changes++; };

        g.SetExtra(":a:", true);
        g.SetExtra(":a:", true); // keine Änderung
        g.SetExtra(":b:", true);
        g.SetExtra(":a:", false);

        Assert.Equal([":b:"], g.Extras);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void NextYearCopiesExtrasAndConfigRoundTrips()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "PC" };
        p.Games.Add(new Game { Name = "Ongoing", Extras = [":counterclockwise_arrows_button:"] });
        doc.Platforms.Add(p);
        var next = doc.CreateNextYear();
        next.Platforms[0].Games[0].SetExtra(":x:", true);

        Assert.Equal([":counterclockwise_arrows_button:"], p.Games[0].Extras); // Original unverändert
        Assert.Equal([":counterclockwise_arrows_button:", ":x:"], next.Platforms[0].Games[0].Extras);

        var dir = Path.Combine(Path.GetTempPath(), "nogaminglog-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LogStore(dir);
            Assert.Empty(store.LoadConfig().ExtraFields);
            store.SaveConfig(new AppConfig { ExtraFields = [new() { Label = "Komplettiert", Code = ":trophy:" }] });
            var loaded = store.LoadConfig();
            Assert.Equal(("Komplettiert", ":trophy:"), (loaded.ExtraFields.Single().Label, loaded.ExtraFields.Single().Code));

            store.Save(next);
            Assert.Equal([":counterclockwise_arrows_button:", ":x:"], store.Load().Platforms[0].Games[0].Extras);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}

public class ReviewFixTests
{
    [Fact]
    public void CommentWithBulletListRoundTrips()
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "Switch" };
        p.Games.Add(new Game { Name = "A", Comment = "Notizen\n- eins\n- zwei" });
        p.Games.Add(new Game { Name = "B" });
        doc.Platforms.Add(p);

        var text = ForumPostWriter.Write(doc);
        var parsed = ForumPostParser.Parse(text);

        var games = parsed.Platforms.Single().Games;
        Assert.Equal(["A", "B"], games.Select(g => g.Name));
        Assert.Equal("Notizen\n- eins\n- zwei", games[0].Comment);
    }

    [Fact]
    public void LeadingStarCodeStaysInName()
    {
        var game = ForumPostParser.Parse("## Switch\n* :star: Super Mario").Platforms.Single().Games.Single();
        Assert.Equal(":star: Super Mario", game.Name);
        Assert.Empty(game.Extras);
    }

    [Theory]
    [InlineData("https://forum.nintendo-online.de/t/24207/5", "https://forum.nintendo-online.de/t//24207/5")]
    [InlineData("https://forum.nintendo-online.de/t/24207/5?u=x", "https://forum.nintendo-online.de/t//24207/5")]
    [InlineData("https://forum.nintendo-online.de/t/2026/453112", "https://forum.nintendo-online.de/t//453112")]
    public void UrlWithoutSlugKeepsTopic(string input, string expected) =>
        Assert.Equal(expected, ForumUrlCleaner.Clean(input));

    [Fact]
    public void CorruptDataFileIsBackedUpAndArchiveIsUsed()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogl-" + Guid.NewGuid());
        try
        {
            var store = new LogStore(dir);
            var good = new LogDocument();
            good.Platforms.Add(new Platform { Name = "Aus Archiv" });
            store.Archive(good, DateTime.Now, "test");
            File.WriteAllText(store.FilePath, "{ kaputt");

            var doc = store.LoadOrRecover(out var warning);

            Assert.NotNull(warning);
            Assert.Equal("Aus Archiv", doc.Platforms.Single().Name);
            Assert.Single(Directory.GetFiles(dir, "gaming-log-defekt-*.json"));
            Assert.Equal("{ kaputt", File.ReadAllText(Directory.GetFiles(dir, "gaming-log-defekt-*.json")[0]));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void CorruptDataFileWithoutArchiveStartsEmpty()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogl-" + Guid.NewGuid());
        try
        {
            Directory.CreateDirectory(dir);
            var store = new LogStore(dir);
            File.WriteAllText(store.FilePath, "{ kaputt");

            var doc = store.LoadOrRecover(out var warning);

            Assert.NotNull(warning);
            Assert.Empty(doc.Platforms);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}

public class ReviewFixTests2
{
    static int CountChanges(LogDocument doc, Action act)
    {
        var n = 0;
        doc.Changed += (_, _) => n++;
        act();
        return n;
    }

    [Fact]
    public void AttachTwiceFiresChangedOnce()
    {
        var doc = LogDocument.CreateDefault();
        doc.Platforms[0].Games.Add(new Game { Name = "A" });
        doc.Attach();
        doc.Attach();
        Assert.Equal(1, CountChanges(doc, () => doc.Platforms[0].Games[0].Name = "B"));
    }

    [Fact]
    public void ClearedItemsNoLongerRaiseChanged()
    {
        var doc = LogDocument.CreateDefault();
        var platform = doc.Platforms[0];
        var game = new Game { Name = "A" };
        platform.Games.Add(game);
        doc.Attach();

        platform.Games.Clear();
        Assert.Equal(0, CountChanges(doc, () => game.Name = "B"));

        doc.Platforms.Clear();
        Assert.Equal(0, CountChanges(doc, () => platform.Name = "X"));
    }

    [Fact]
    public void ArchivesInSameSecondDoNotOverwrite()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nogl-" + Guid.NewGuid());
        try
        {
            var store = new LogStore(dir);
            var now = new DateTime(2026, 1, 2, 3, 4, 5);
            var a = store.Archive(LogDocument.CreateDefault(), now, "a/b:c");
            var b = store.Archive(LogDocument.CreateDefault(), now, "a/b:c");

            Assert.NotEqual(a, b);
            Assert.True(File.Exists(a) && File.Exists(b));
            Assert.Equal(2, store.ListArchives().Count);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void LegacyDetailsBeforeCommentIsKept()
    {
        var game = System.Text.Json.JsonSerializer.Deserialize<Game>("{\"Details\":\"| a | b |\",\"Comment\":\"x\"}")!;
        Assert.StartsWith("x\n", game.Comment);
        Assert.Contains("| a | b |", game.Comment);
        Assert.DoesNotContain("\"Details\"", System.Text.Json.JsonSerializer.Serialize(game));
    }

    [Theory]
    [InlineData("Zelda [HD]", "https://example.org/a")]
    [InlineData("Lone ] bracket", "https://example.org/a")]
    [InlineData("A -> B", "")]
    [InlineData("Mit [Klammer] und -> Pfeil", "https://example.org/a")]
    public void NamesWithBracketsAndArrowsRoundTrip(string name, string link)
    {
        var doc = new LogDocument();
        var p = new Platform { Name = "Switch" };
        p.Games.Add(new Game { Name = name, Link = link, Comment = "gut" });
        doc.Platforms.Add(p);

        var game = ForumPostParser.Parse(ForumPostWriter.Write(doc)).Platforms.Single().Games.Single();

        Assert.Equal(name, game.Name);
        Assert.Equal(link, game.Link);
        Assert.Equal("gut", game.Comment);
    }

    [Fact]
    public void HandWrittenNestedBracketsAreParsedAsLink()
    {
        var game = ForumPostParser.Parse("## Switch\n* [Zelda [HD]](https://example.org/a) → ok").Platforms.Single().Games.Single();
        Assert.Equal("Zelda [HD]", game.Name);
        Assert.Equal("https://example.org/a", game.Link);
    }
}

public class FirstStartTests
{
    [Fact]
    public void FirstStartShowsSnesExample()
    {
        var store = new LogStore(Path.Combine(Path.GetTempPath(), "nogl-" + Guid.NewGuid()));

        var platform = Assert.Single(store.Load().Platforms);

        Assert.Equal("Super Nintendo Entertainment System", platform.Name);
        Assert.Equal(
            [
                ("Super Mario World", true, false, false, "Welt 4 abgeschlossen"),
                ("Super Metroid", false, true, false, ""),
                ("The Legend of Zelda: A Link to the Past", true, false, true, "Der Eistempel hat mich gebrochen"),
            ],
            platform.Games.Select(g => (g.Name, g.Played, g.Completed, g.Aborted, g.Comment)));
    }
}
