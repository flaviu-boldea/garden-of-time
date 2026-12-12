using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace GardenOfTime.Tests.Specs;

public class ArticleTests
{
    private const string Origin = "https://gradinatimpului.ro";
    private static readonly string Root = FindRoot();
    private static readonly string WebRoot = Path.Combine(Root, "src", "GardenOfTime.Web", "wwwroot");
    private static readonly string ArticlesDir = Path.Combine(WebRoot, "articole");
    private static readonly CultureInfo Romanian = CultureInfo.GetCultureInfo("ro-RO");

    private record Article(string Slug, string Title, string Date, string Summary, string? Cover);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "specs", "_template.md"))) return dir.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static Article[] Articles() =>
        JsonSerializer.Deserialize<Article[]>(File.ReadAllText(Path.Combine(ArticlesDir, "articles.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    private static string ArticleUrl(string slug) => $"/articole/{slug}/";
    private static XDocument Page(string path) => XDocument.Load(path);
    private static string Attr(XElement element, string name) => (string?)element.Attribute(name) ?? "";
    private static bool HasClass(XElement element, string name) =>
        Attr(element, "class").Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name);
    private static string DateText(string date) =>
        DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("d MMMM yyyy", Romanian);

    private static XElement[] AssertCover(Article article, XDocument page)
    {
        var galleries = page.Descendants("div").Where(e => HasClass(e, "article-gallery")).ToArray();
        var images = galleries.SelectMany(g => g.Descendants("img")).ToArray();
        var ogImages = page.Descendants("meta").Where(m => Attr(m, "property") == "og:image").ToArray();
        if (article.Cover is null)
        {
            Assert.Empty(galleries);
            Assert.Empty(ogImages);
        }
        else
        {
            Assert.Single(galleries);
            Assert.NotEmpty(images);
            Assert.Equal(article.Cover, ArticleUrl(article.Slug) + Attr(images[0], "src"));
            Assert.Equal(Origin + article.Cover, Attr(Assert.Single(ogImages), "content"));
        }
        return images;
    }

    [Fact]
    public void Article_without_photos_does_not_need_a_gallery_or_sharing_image()
    {
        var article = new Article("exemplu", "Exemplu", "2026-01-01", "Rezumat", null);
        var page = XDocument.Parse("<html><head></head><body><p>Text</p></body></html>");
        Assert.Empty(AssertCover(article, page));
    }

    [Fact]
    public void Staged_article_photos_are_not_in_the_pull_request_or_published_site()
    {
        Assert.False(Directory.Exists(Path.Combine(Root, "articole", "_incoming")));
        Assert.False(Directory.Exists(Path.Combine(ArticlesDir, "_incoming")));
    }

    [Fact]
    [Spec("GOT-003.16")]
    public void Article_issue_form_has_the_required_fields_and_label()
    {
        var path = Path.Combine(Root, ".github", "ISSUE_TEMPLATE", "articol-nou.yml");
        Assert.True(File.Exists(path));
        var form = File.ReadAllText(path);
        Assert.Matches(@"(?m)^labels:\s*\[\s*[""']?articol[""']?\s*\]\s*$", form);
        Assert.Matches(@"(?m)^title:\s*[""']Articol: [""']\s*$", form);
        foreach (var (id, type, required) in new[]
        {
            ("rezumat", "textarea", true),
            ("text", "textarea", true), ("data", "input", true),
            ("fotografii", "textarea", false),
            ("surse", "textarea", false), ("serie", "input", false)
        })
        {
            var field = Assert.Single(Regex.Split(form, @"(?m)^  - type: ").Skip(1),
                block => Regex.IsMatch(block, $@"(?m)^    id: {id}\s*$"));
            Assert.StartsWith(type + "\n", field.Replace("\r\n", "\n"));
            Assert.Matches($@"(?m)^      required: {required.ToString().ToLowerInvariant()}\s*$", field);
        }
    }

    [Fact]
    [Spec("GOT-003.1")]
    [Spec("GOT-003.2")]
    public void Article_pages_are_romanian_and_slugs_are_unique_and_url_safe()
    {
        var articles = Articles();
        Assert.NotEmpty(articles);
        Assert.Equal(articles.Length, articles.Select(a => a.Slug).Distinct(StringComparer.Ordinal).Count());
        foreach (var article in articles)
        {
            Assert.Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$", article.Slug);
            var page = Page(Path.Combine(ArticlesDir, article.Slug, "index.html"));
            Assert.Equal("ro", Attr(page.Root!, "lang"));
        }
    }

    [Fact]
    [Spec("GOT-003.3")]
    [Spec("GOT-003.4")]
    [Spec("GOT-003.5")]
    [Spec("GOT-003.11")]
    public void Article_photos_and_sharing_metadata_match_the_list()
    {
        foreach (var article in Articles())
        {
            var page = Page(Path.Combine(ArticlesDir, article.Slug, "index.html"));
            Assert.Equal(article.Title, page.Descendants("h1").Single().Value);
            var time = page.Descendants("time").Single();
            Assert.Equal(article.Date, Attr(time, "datetime"));
            Assert.Equal(DateText(article.Date), time.Value);
            Assert.Contains(page.Descendants("div"), e => HasClass(e, "article-copy")
                && e.Elements("p").Any(p => !string.IsNullOrWhiteSpace(p.Value)));
            Assert.Contains(page.Descendants("header"), e => HasClass(e, "site-header"));
            Assert.Contains(page.Descendants("footer"), e => HasClass(e, "site-footer"));
            AssertCover(article, page);
            foreach (var image in page.Descendants("img"))
            {
                Assert.False(string.IsNullOrWhiteSpace(Attr(image, "alt")));
                var src = Attr(image, "src");
                Assert.True(File.Exists(Path.GetFullPath(Path.Combine(ArticlesDir, article.Slug, src))));
            }
            Assert.Contains(article.Title, page.Descendants("title").Single().Value);
            string Meta(string key, string value) =>
                Attr(page.Descendants("meta").Single(m => Attr(m, key) == value), "content");
            Assert.Equal(article.Summary, Meta("name", "description"));
            Assert.Equal(article.Title, Meta("property", "og:title"));
            Assert.Equal(article.Summary, Meta("property", "og:description"));
        }
    }

    [Fact]
    [Spec("GOT-003.8")]
    [Spec("GOT-003.9")]
    [Spec("GOT-003.10")]
    [Spec("GOT-003.21")]
    public void Index_feed_and_article_folders_match_the_single_list()
    {
        var articles = Articles();
        var index = Page(Path.Combine(ArticlesDir, "index.html"));
        Assert.Equal("ro", Attr(index.Root!, "lang"));
        var cards = index.Descendants("article").Where(e => HasClass(e, "article-list-item")).ToArray();
        var rss = XDocument.Load(Path.Combine(ArticlesDir, "rss.xml"));
        Assert.Equal("rss", rss.Root!.Name.LocalName);
        Assert.Equal("2.0", Attr(rss.Root, "version"));
        var channel = Assert.Single(rss.Root.Elements("channel"));
        Assert.All(new[] { "title", "link", "description" }, name => Assert.False(string.IsNullOrWhiteSpace((string?)channel.Element(name))));
        var items = channel.Elements("item").ToArray();

        var folders = Directory.GetDirectories(ArticlesDir).Select(Path.GetFileName).Cast<string>();
        var cardUrls = cards.Select(c => Attr(c.Descendants("a").First(), "href"));
        var itemUrls = items.Select(i => (string?)i.Element("link") ?? "");
        Assert.True(ListsMatch(articles.Select(a => a.Slug), folders, cardUrls, itemUrls));
        Assert.Equal(articles.OrderByDescending(a => a.Date, StringComparer.Ordinal).Select(a => ArticleUrl(a.Slug)), cardUrls);

        foreach (var article in articles)
        {
            var card = Assert.Single(cards, c => Attr(c.Descendants("a").First(), "href") == ArticleUrl(article.Slug));
            Assert.Equal(article.Title, card.Descendants("h2").Single().Value);
            Assert.Contains(card.Descendants("p"), p => p.Value == article.Summary);
            var time = card.Descendants("time").Single();
            Assert.Equal(article.Date, Attr(time, "datetime"));
            Assert.Equal(DateText(article.Date), time.Value);
            var cardImages = card.Descendants("img").ToArray();
            if (article.Cover is null)
                Assert.Empty(cardImages);
            else
                Assert.Equal(article.Cover, Attr(Assert.Single(cardImages), "src"));
            var item = Assert.Single(items, i => (string?)i.Element("link") == Origin + ArticleUrl(article.Slug));
            Assert.Equal(article.Title, (string?)item.Element("title"));
            Assert.Equal(article.Summary, (string?)item.Element("description"));
            Assert.Equal(Origin + ArticleUrl(article.Slug), (string?)item.Element("guid"));
            var pubDate = DateTimeOffset.ParseExact((string)item.Element("pubDate")!, "r", CultureInfo.InvariantCulture);
            Assert.Equal(article.Date, pubDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }

    private static bool ListsMatch(IEnumerable<string> slugs, IEnumerable<string> folders, IEnumerable<string> cards, IEnumerable<string> items)
    {
        var expected = slugs.Select(ArticleUrl).Order(StringComparer.Ordinal).ToArray();
        return expected.SequenceEqual(folders.Select(ArticleUrl).Order(StringComparer.Ordinal))
            && expected.SequenceEqual(cards.Order(StringComparer.Ordinal))
            && expected.SequenceEqual(items.Select(url => url.StartsWith(Origin, StringComparison.Ordinal) ? url[Origin.Length..] : url).Order(StringComparer.Ordinal));
    }

    [Theory]
    [Spec("GOT-003.21")]
    [InlineData("folder")]
    [InlineData("index")]
    [InlineData("rss")]
    public void Missing_entries_are_detected(string missing)
    {
        string[] slugs = ["exemplu"];
        string[] folders = missing == "folder" ? ["exemplu", "omitted"] : ["exemplu"];
        string[] cards = missing == "index" ? [] : [ArticleUrl("exemplu")];
        string[] items = missing == "rss" ? [] : [Origin + ArticleUrl("exemplu")];
        Assert.False(ListsMatch(slugs, folders, cards, items));
    }

    private static string? LinkedArticleSlug(string source, string href)
    {
        if (!Uri.TryCreate(new Uri(Origin + source), System.Net.WebUtility.HtmlDecode(href), out var uri)
            || uri.Scheme is not ("http" or "https")
            || !string.Equals(uri.Host, new Uri(Origin).Host, StringComparison.OrdinalIgnoreCase))
            return null;
        var match = Regex.Match(Uri.UnescapeDataString(uri.AbsolutePath), @"^/articole/([^/.]+)(?:/|$)");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static IEnumerable<string> HtmlLinks(string html) =>
        Regex.Matches(html, """<a\b[^>]*\bhref\s*=\s*["']([^"']*)["']""", RegexOptions.IgnoreCase)
            .Select(match => match.Groups[1].Value);

    [Fact]
    [Spec("GOT-005.12")]
    public void Page_and_feed_article_links_exist_in_the_article_list()
    {
        var slugs = Articles().Select(article => article.Slug).ToHashSet(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(WebRoot, "*.html", SearchOption.AllDirectories)
            .Where(file => file != Path.Combine(ArticlesDir, "template.html")))
        {
            var source = "/" + Path.GetRelativePath(WebRoot, file).Replace(Path.DirectorySeparatorChar, '/');
            foreach (var href in HtmlLinks(File.ReadAllText(file)))
            {
                var slug = LinkedArticleSlug(source, href);
                Assert.True(slug is null || slugs.Contains(slug), $"{source} links to missing article: {href}");
            }
        }

        var feed = XDocument.Load(Path.Combine(ArticlesDir, "rss.xml"));
        var links = feed.Descendants().Where(e => e.Name.LocalName is "link" or "guid").Select(e => e.Value)
            .Concat(feed.Descendants("description").SelectMany(e => HtmlLinks(e.Value)));
        foreach (var href in links)
        {
            var slug = LinkedArticleSlug("/articole/rss.xml", href);
            Assert.True(slug is null || slugs.Contains(slug), $"RSS links to missing article: {href}");
        }
    }

    [Theory]
    [InlineData("/index.html", "/articole/lipsa/", "lipsa")]
    [InlineData("/articole/index.html", "lipsa/?ref=feed#text", "lipsa")]
    [InlineData("/articole/exemplu/index.html", "../lipsa/", "lipsa")]
    [InlineData("/index.html", "https://gradinatimpului.ro/articole/lipsa", "lipsa")]
    [InlineData("/index.html", "https://example.com/articole/lipsa/", null)]
    [InlineData("/index.html", "/articole/", null)]
    [InlineData("/index.html", "/articole/articles.css", null)]
    public void Article_links_resolve_relative_and_absolute_urls(string source, string href, string? expected) =>
        Assert.Equal(expected, LinkedArticleSlug(source, href));

    [Fact]
    public void Missing_article_links_in_page_and_feed_are_detected()
    {
        var known = new HashSet<string> { "existent" };
        var page = """<a href="/articole/lipsa/">Articol</a>""";
        var feed = XDocument.Parse("<rss><channel><item><link>/articole/sters/</link></item></channel></rss>");
        var links = HtmlLinks(page).Concat(feed.Descendants("link").Select(link => link.Value));
        Assert.Equal(new[] { "lipsa", "sters" }, links.Select(link => LinkedArticleSlug("/index.html", link))
            .Where(slug => slug is not null && !known.Contains(slug)));
    }

    [Fact]
    [Spec("GOT-003.13")]
    public void Noindex_is_global_except_for_the_construction_page()
    {
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(WebRoot, "staticwebapp.config.json")));
        var root = config.RootElement;
        Assert.Equal("noindex, nofollow", root.GetProperty("globalHeaders").GetProperty("X-Robots-Tag").GetString());
        var routes = root.GetProperty("routes").EnumerateArray().ToArray();
        var construction = Assert.Single(routes, route => route.GetProperty("route").GetString() == "/construction.html");
        Assert.Equal("", construction.GetProperty("headers").GetProperty("X-Robots-Tag").GetString());
        Assert.DoesNotContain(routes, route => route.GetProperty("route").GetString() != "/construction.html"
            && route.TryGetProperty("headers", out var headers) && headers.TryGetProperty("X-Robots-Tag", out _));
    }

    [Fact]
    [Spec("GOT-003.14")]
    public void Indexing_files_and_feed_links_are_absent_before_launch()
    {
        Assert.False(File.Exists(Path.Combine(WebRoot, "robots.txt")));
        Assert.False(File.Exists(Path.Combine(WebRoot, "sitemap.xml")));
        foreach (var html in Directory.EnumerateFiles(WebRoot, "*.html", SearchOption.AllDirectories))
            Assert.DoesNotMatch(new Regex("""(?:href|src)\s*=\s*["'][^"']*rss\.xml""", RegexOptions.IgnoreCase), File.ReadAllText(html));
    }

    [Fact]
    [Spec("GOT-003.24")]
    public void Main_navigation_links_to_the_articles_index()
    {
        var pages = Directory.EnumerateFiles(WebRoot, "*.html", SearchOption.AllDirectories)
            .Where(p => !string.Equals(Path.GetFileName(p), "index.html", StringComparison.OrdinalIgnoreCase) || Path.GetDirectoryName(p) != WebRoot)
            .Where(p => File.ReadAllText(p).Contains("class=\"main-nav\"")).ToArray();
        Assert.True(pages.Length >= 8);
        foreach (var page in pages)
            Assert.Matches("""<nav class="main-nav"[^>]*>(?:(?!</nav>).)*<a href="/?articole/"[^>]*>Articole</a>""",
                File.ReadAllText(page).Replace("\r", "").Replace("\n", " "));
    }
}
