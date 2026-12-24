namespace GardenOfTime.Tests.Specs;

public class ChatTests
{
    private static readonly string Root = FindRoot();
    private static readonly string WebRoot = Path.Combine(Root, "src", "GardenOfTime.Web", "wwwroot");
    private static readonly string Script = File.ReadAllText(Path.Combine(WebRoot, "script.js"));
    private static readonly string Styles = File.ReadAllText(Path.Combine(WebRoot, "styles.css"));

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "specs", "_template.md"))) return dir.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    [Fact]
    [Spec("GOT-002.1")]
    [Spec("GOT-002.8")]
    public void Greeting_and_header_introduce_boldicu_and_backend_identity_is_configured()
    {
        Assert.Contains("Sunt Boldicu", Script);
        Assert.Contains("<strong>Boldicu</strong>", Script);

        var program = File.ReadAllText(Path.Combine(Root, "src", "GardenOfTime.Web", "Program.cs"));
        Assert.Contains("You are Boldicu", program);
        Assert.Contains("Reply in the user's language", program);
        Assert.Contains("Never tell visitors to visit the website", program);
    }

    [Fact]
    [Spec("GOT-002.2")]
    public void Launcher_has_a_face_label_and_is_present_on_shared_pages()
    {
        Assert.Contains("chat-launcher-face", Script);
        Assert.Contains("Boldicu", Script);
        Assert.Contains("chat-launcher", Styles);

        foreach (var html in Directory.EnumerateFiles(WebRoot, "*.html", SearchOption.AllDirectories))
        {
            var content = File.ReadAllText(html);
            if (html.EndsWith("construction.html", StringComparison.OrdinalIgnoreCase))
            {
                Assert.DoesNotContain("script.js", content);
                Assert.DoesNotContain("hero-caption", content);
            }
            else
                Assert.Contains("script.js", content);
        }

        Assert.Contains("images.unsplash.com/photo-1500382017468", Styles);
        Assert.DoesNotContain("Buzaiel_varful_dealului_din_spatele_gradinii.jpg", Styles);
    }

    [Fact]
    [Spec("GOT-002.3")]
    public void Launcher_animation_respects_reduced_motion()
    {
        Assert.Contains("@keyframes chat-bob", Styles);
        Assert.Contains("prefers-reduced-motion", Styles);
        Assert.Contains(".chat-launcher { animation: none", Styles);
    }

    [Fact]
    [Spec("GOT-002.4")]
    public void Closed_chat_shows_a_teaser_after_a_delay_and_opening_hides_it()
    {
        Assert.Contains("chat-teaser", Script);
        var greeting = "Salut! Sunt asistentul Grădinii Timpului. Cu ce te pot ajuta astăzi: ai nevoie de informații sau vrei să faci o rezervare?";
        Assert.Contains(greeting, Script);
        Assert.DoesNotContain("Bună! Sunt Boldicu", Script);
        Assert.Contains("window.setTimeout", Script);
        Assert.Contains("teaser.hidden = false", Script);
        Assert.Contains("teaser.hidden = true", Script);
    }

    [Fact]
    [Spec("GOT-002.5")]
    [Spec("GOT-002.6")]
    [Spec("GOT-002.7")]
    public void First_screen_suggestions_send_messages_and_hide_after_first_message()
    {
        foreach (var topic in new[] { "Despre grădină", "Tarife", "Aleea terapeutică", "Experiențe", "Direcții", "Rezervare" })
            Assert.Contains(topic, Script);
        Assert.Contains("button.dataset.chatTopic", Script);
        Assert.Contains("sendMessage(button.dataset.chatTopic)", Script);
        Assert.Contains("suggestions.hidden = true", Script);
        Assert.Contains("hasSentMessage = true", Script);
    }
}
