using System.Net;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi.Tests;

public class SendTests
{
    private const string Accepted = """{"messaging_product":"whatsapp","contacts":[{"input":"+5511999998888","wa_id":"5511999998888"}],"messages":[{"id":"wamid.1","message_status":"accepted"}]}""";

    private static readonly WhatsAppRecipient Maria = WhatsAppRecipient.FromPhoneNumber("+55 (11) 99999-8888");

    private static void AssertBody(FakeMeta meta, string expected) =>
        Assert.That(JsonNode.DeepEquals(meta.Body, JsonNode.Parse(expected)), Is.True, meta.Body.ToJsonString());

    [Test]
    public async Task Text_goes_out_from_the_configured_number()
    {
        using var meta = new FakeMeta().Answers(Accepted);

        var result = await meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("Olá")));

        Assert.That(result, Is.EqualTo(new WhatsAppSendResult("wamid.1", "accepted")));
        Assert.That(meta.Requests[0].Url, Is.EqualTo("https://graph.facebook.com/v26.0/111/messages"));
        Assert.That(meta.Requests[0].Token, Is.EqualTo("default-token"));
        AssertBody(meta, """{"messaging_product":"whatsapp","recipient_type":"individual","to":"+5511999998888","type":"text","text":{"preview_url":false,"body":"Olá"}}""");
    }

    [Test]
    public async Task Each_message_can_use_the_number_and_token_of_its_customer()
    {
        using var meta = new FakeMeta().Answers(Accepted);

        await meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(WhatsAppRecipient.FromUserId("BR.123"), new WhatsAppText("Oi"))
        {
            From = new WhatsAppSender("999") { AccessToken = "customer-token", AccountId = "888" },
            ReplyToMessageId = "wamid.0",
            CallbackData = "appointment-7"
        });

        Assert.That(meta.Requests[0].Url, Does.EndWith("/999/messages"));
        Assert.That(meta.Requests[0].Token, Is.EqualTo("customer-token"));
        AssertBody(meta, """{"messaging_product":"whatsapp","messaging_account_id":"888","recipient_type":"individual","recipient":"BR.123","type":"text","text":{"preview_url":false,"body":"Oi"},"context":{"message_id":"wamid.0"},"biz_opaque_callback_data":"appointment-7"}""");
    }

    [Test]
    public async Task Template_carries_header_variables_and_buttons()
    {
        using var meta = new FakeMeta().Answers(Accepted);

        await meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppTemplate("appointment_confirmation", "pt_BR")
        {
            HeaderMedia = WhatsAppMedia.FromId(WhatsAppMediaType.Document, "media-1") with { FileName = "a.pdf" },
            Body = [new("Maria", "name"), new("10:00", "time")],
            Buttons = [new(0, WhatsAppTemplateButtonType.QuickReply, "confirm-7"), new(1, WhatsAppTemplateButtonType.Url, "7")]
        }));

        AssertBody(meta, """
        {"messaging_product":"whatsapp","recipient_type":"individual","to":"+5511999998888","type":"template","template":{
          "name":"appointment_confirmation","language":{"code":"pt_BR"},"components":[
            {"type":"header","parameters":[{"type":"document","document":{"id":"media-1","filename":"a.pdf"}}]},
            {"type":"body","parameters":[{"type":"text","parameter_name":"name","text":"Maria"},{"type":"text","parameter_name":"time","text":"10:00"}]},
            {"type":"button","sub_type":"quick_reply","index":"0","parameters":[{"type":"payload","payload":"confirm-7"}]},
            {"type":"button","sub_type":"url","index":"1","parameters":[{"type":"text","text":"7"}]}]}}
        """);
    }

    [Test]
    public async Task Buttons_are_an_interactive_message()
    {
        using var meta = new FakeMeta().Answers(Accepted);

        await meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppButtons("Confirma?", [new("yes", "Sim"), new("no", "Não")]) { Footer = "Nuv Tools" }));

        AssertBody(meta, """
        {"messaging_product":"whatsapp","recipient_type":"individual","to":"+5511999998888","type":"interactive","interactive":{
          "type":"button","body":{"text":"Confirma?"},"footer":{"text":"Nuv Tools"},"action":{"buttons":[
            {"type":"reply","reply":{"id":"yes","title":"Sim"}},{"type":"reply","reply":{"id":"no","title":"Não"}}]}}}
        """);
    }

    [Test]
    public async Task What_Meta_cannot_honor_is_refused_before_sending()
    {
        using var meta = new FakeMeta();
        var service = meta.Get<IWhatsAppService>();

        await Assert.ThrowsAsync<NotSupportedException>(() => service.SendAsync(new WhatsAppMessage(Maria, WhatsAppMedia.FromId(WhatsAppMediaType.Audio, "1") with { Caption = "x" })));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SendAsync(new WhatsAppMessage(Maria, new WhatsAppButtons("x", []))));
        Assert.That(meta.Requests, Is.Empty);
    }

    [TestCase("11999998888")]
    [TestCase("5511999998888")]
    [TestCase("+55abc")]
    public void A_number_without_country_code_is_refused(string number) =>
        Assert.Throws<ArgumentException>(() => WhatsAppRecipient.FromPhoneNumber(number));

    [Test]
    public async Task Error_carries_what_Meta_said()
    {
        using var meta = new FakeMeta().Answers("""{"error":{"message":"(#131047) Re-engagement message","type":"OAuthException","code":131047,"error_data":{"messaging_product":"whatsapp","details":"More than 24 hours"},"fbtrace_id":"T1"}}""", HttpStatusCode.BadRequest);

        var error = (await Assert.ThrowsAsync<MetaWhatsAppException>(() => meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("x")))))!;

        Assert.That((error.ErrorCode, error.TraceId, error.IsTransient, error.StatusCode), Is.EqualTo((131047, "T1", false, HttpStatusCode.BadRequest)));
        Assert.That(error.Message, Does.Contain("More than 24 hours"));
    }

    [Test]
    public async Task A_message_refused_by_the_rate_limit_is_sent_again()
    {
        using var meta = new FakeMeta().Answers("{}", HttpStatusCode.TooManyRequests).Answers(Accepted);

        await meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("x")));

        Assert.That(meta.Requests, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task A_message_that_may_have_been_accepted_is_never_sent_twice()
    {
        using var failed = new FakeMeta().Answers("{}", HttpStatusCode.InternalServerError);
        await Assert.ThrowsAsync<MetaWhatsAppException>(() => failed.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("x"))));
        Assert.That(failed.Requests, Has.Count.EqualTo(1));

        using var cut = new FakeMeta().Throws(new HttpRequestException(HttpRequestError.ResponseEnded));
        await Assert.ThrowsAsync<HttpRequestException>(() => cut.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("x"))));
        Assert.That(cut.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task A_missing_setting_names_itself()
    {
        using var meta = new FakeMeta(("AccessToken", null));

        var error = (await Assert.ThrowsAsync<MetaWhatsAppException>(() => meta.Get<IWhatsAppService>().SendAsync(new WhatsAppMessage(Maria, new WhatsAppText("x")))))!;

        Assert.That(error.Message, Is.EqualTo("MetaWhatsApp:AccessToken is not configured."));
    }

    [Test]
    public async Task Media_is_uploaded_and_downloaded_with_the_token()
    {
        using var meta = new FakeMeta()
            .Answers("""{"id":"media-1"}""")
            .Answers("""{"url":"https://lookaside.example/file?x=1","mime_type":"application/pdf","id":"media-1"}""")
            .Answers("PDF");
        var service = meta.Get<IWhatsAppService>();

        Assert.That(await service.UploadMediaAsync(new WhatsAppFile("abc"u8.ToArray(), "application/pdf", "a.pdf")), Is.EqualTo("media-1"));
        Assert.That(meta.Requests[0].Body, Does.Contain("messaging_product").And.Contain("a.pdf").And.Contain("abc"));

        var file = await service.DownloadMediaAsync("media-1");

        Assert.That(file.Content, Is.EqualTo("PDF"u8.ToArray()));
        Assert.That(file.ContentType, Is.EqualTo("application/pdf"));
        Assert.That(meta.Requests[2], Is.EqualTo(("GET", "https://lookaside.example/file?x=1", "default-token", "")));
    }

    [Test]
    public async Task The_token_never_follows_an_unencrypted_address()
    {
        using var meta = new FakeMeta().Answers("""{"url":"http://lookaside.example/file"}""");

        await Assert.ThrowsAsync<MetaWhatsAppException>(() => meta.Get<IWhatsAppService>().DownloadMediaAsync("media-1"));
        Assert.That(meta.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Read_receipt()
    {
        using var meta = new FakeMeta().Answers("""{"success":true}""");

        await meta.Get<IWhatsAppService>().MarkAsReadAsync("wamid.9");

        AssertBody(meta, """{"messaging_product":"whatsapp","status":"read","message_id":"wamid.9"}""");
    }

    [Test]
    public void The_token_is_not_in_the_text_of_the_records()
    {
        Assert.That(new WhatsAppSender("1") { AccessToken = "hidden" }.ToString(), Does.Not.Contain("hidden"));
        Assert.That(new WhatsAppAccount("1") { AccessToken = "hidden" }.ToString(), Does.Not.Contain("hidden"));
    }
}
