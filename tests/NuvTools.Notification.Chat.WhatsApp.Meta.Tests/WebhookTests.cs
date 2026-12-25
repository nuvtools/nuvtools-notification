using System.Security.Cryptography;
using System.Text;

namespace NuvTools.Notification.Chat.WhatsApp.Meta.Tests;

public class WebhookTests
{
    private FakeMeta _meta = null!;
    private IChatWebhookService _webhook = null!;

    [SetUp]
    public void SetUp()
    {
        _meta = new FakeMeta();
        _webhook = _meta.Get<IChatWebhookService>();
    }

    [TearDown]
    public void TearDown() => _meta.Dispose();

    private Task<ChatWebhookResult> ReceiveAsync(byte[] body, string? signature)
    {
        var headers = new Dictionary<string, string>();

        // In lower case, as HTTP/2 delivers it.
        if (signature is not null)
            headers["x-hub-signature-256"] = signature;

        return _webhook.ReceiveAsync(new ChatWebhookRequest("POST", body) { Headers = headers });
    }

    private Task<ChatWebhookResult> ConfirmAsync(string mode, string? token)
    {
        var query = new Dictionary<string, string> { ["hub.mode"] = mode, ["hub.challenge"] = "42" };

        if (token is not null)
            query["hub.verify_token"] = token;

        return _webhook.ReceiveAsync(new ChatWebhookRequest("GET", default) { Query = query });
    }

    private static string Sign(byte[] body) => "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData("secret"u8, body));

    private async Task<MetaWhatsAppNotification> ReadAsync(string field, string value)
    {
        var body = Encoding.UTF8.GetBytes(
            $$"""{"object":"whatsapp_business_account","entry":[{"id":"888","changes":[{"field":"{{field}}","value":{{value}}}]}]}""");

        return (MetaWhatsAppNotification)(await ReceiveAsync(body, Sign(body))).Notification;
    }

    [Test]
    public void Both_services_name_the_same_channel() =>
        Assert.That((_webhook.Channel, _meta.Get<IChatService>().Channel), Is.EqualTo(("WhatsApp", "WhatsApp")));

    [Test]
    public async Task Address_is_confirmed_only_with_the_right_token()
    {
        var confirmed = await ConfirmAsync("subscribe", "verify");

        Assert.That((confirmed.IsAccepted, confirmed.Answer, confirmed.AnswerContentType), Is.EqualTo((true, "42", "text/plain")));
        Assert.That(await ConfirmAsync("subscribe", "other"), Is.EqualTo(ChatWebhookResult.Refused));
        Assert.That(await ConfirmAsync("subscribe", null), Is.EqualTo(ChatWebhookResult.Refused));
        Assert.That(await ConfirmAsync("other", "verify"), Is.EqualTo(ChatWebhookResult.Refused));
    }

    [Test]
    public async Task A_missing_verify_token_never_matches_an_empty_one()
    {
        using var meta = new FakeMeta(("WebhookVerifyToken", ""));
        var request = new ChatWebhookRequest("GET", default) { Query = new Dictionary<string, string> { ["hub.mode"] = "subscribe", ["hub.verify_token"] = "" } };

        await Assert.ThrowsAsync<MetaWhatsAppException>(async () => await meta.Get<IChatWebhookService>().ReceiveAsync(request));
    }

    [Test]
    public async Task Signature_is_checked_over_the_exact_bytes()
    {
        var body = """{"a":"é"}"""u8.ToArray();
        var signature = Sign(body);

        Assert.That((await ReceiveAsync(body, signature)).IsAccepted, Is.True);
        Assert.That((await ReceiveAsync("""{"a":"e"}"""u8.ToArray(), signature)).IsAccepted, Is.False);

        foreach (var invalid in new[] { null, "", "sha256=", "sha256=zz", signature[7..] })
            Assert.That((await ReceiveAsync(body, invalid)).IsAccepted, Is.False, invalid);
    }

    [Test]
    public async Task Tapped_template_button()
    {
        var message = (await ReadAsync("messages", """
        {"messaging_product":"whatsapp","metadata":{"display_phone_number":"15550783881","phone_number_id":"999"},
         "contacts":[{"profile":{"name":"Maria"},"wa_id":"5511999998888","user_id":"BR.1"}],
         "messages":[{"context":{"from":"15550783881","id":"wamid.sent"},"from":"5511999998888","from_user_id":"BR.1","id":"wamid.in",
           "timestamp":"1750091045","type":"button","button":{"payload":"confirm-7","text":"Confirmar"}}]}
        """)).Messages.Single();

        Assert.That((message.Id, message.SenderId, message.AccountId, message.Type, message.Text, message.ButtonId, message.ReplyToMessageId),
            Is.EqualTo(("wamid.in", "999", "888", "button", "Confirmar", "confirm-7", "wamid.sent")));
        Assert.That(message.From, Is.EqualTo(new ChatContact { PhoneNumber = "+5511999998888", Id = "BR.1", Name = "Maria" }));
        Assert.That(message.Timestamp, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1750091045)));
        Assert.That(message.ToRecipient().PhoneNumber, Is.EqualTo("+5511999998888"));
    }

    [Test]
    public async Task Tapped_reply_button_text_document_and_an_unknown_kind()
    {
        var messages = (await ReadAsync("messages", """
        {"metadata":{"phone_number_id":"999"},"messages":[
          {"from_user_id":"BR.1","id":"1","timestamp":"1","type":"interactive","interactive":{"type":"button_reply","button_reply":{"id":"yes","title":"Sim"}}},
          {"from":"5511","id":"2","timestamp":"1","type":"text","text":{"body":"Oi"}},
          {"from":"5511","id":"3","timestamp":"1","type":"document","document":{"id":"m1","mime_type":"application/pdf","filename":"a.pdf","caption":"Exame"}},
          {"from":"5511","id":"4","timestamp":"1","type":"contacts","contacts":[{"name":{}}]},
          {"from":"5511","id":"5","timestamp":"1","type":"unsupported","errors":[{"code":131051,"title":"Unsupported","error_data":{"details":"d"}}]}]}
        """)).Messages;

        Assert.That((messages[0].ButtonId, messages[0].Text), Is.EqualTo(("yes", "Sim")));
        Assert.That(messages[0].ToRecipient().Id, Is.EqualTo("BR.1"));
        Assert.That(messages[1].Text, Is.EqualTo("Oi"));
        Assert.That(messages[2].Files, Is.EqualTo(new[] { new ChatReceivedFile("m1", "application/pdf", "a.pdf") }));
        Assert.That(messages[2].Text, Is.EqualTo("Exame"));
        Assert.That((messages[3].Type, messages[3].Text), Is.EqualTo(("contacts", (string?)null)));
        Assert.That(messages[4].Errors, Is.EqualTo(new[] { new ChatError("131051", "Unsupported", "d") }));
    }

    [Test]
    public async Task Delivery_statuses()
    {
        var statuses = (await ReadAsync("messages", """
        {"metadata":{"phone_number_id":"999"},"statuses":[
          {"id":"wamid.1","status":"delivered","timestamp":"1750091045","recipient_id":"5511","biz_opaque_callback_data":"appointment-7"},
          {"id":"wamid.2","status":"failed","timestamp":"1750091045","errors":[{"code":131026,"title":"Undeliverable","error_data":{"details":"d"}}]},
          {"id":"wamid.3","status":"something_new","timestamp":"1750091045"}]}
        """)).Statuses;

        Assert.That(statuses.Select(s => s.Status), Is.EqualTo(new[] { ChatMessageStatus.Delivered, ChatMessageStatus.Failed, ChatMessageStatus.Unknown }));
        Assert.That(statuses[0].CallbackData, Is.EqualTo("appointment-7"));
        Assert.That(statuses[1].Errors.Single().Code, Is.EqualTo("131026"));
    }

    [Test]
    public async Task Template_status_with_a_numeric_identifier()
    {
        var update = (await ReadAsync("message_template_status_update", """
        {"event":"APPROVED","message_template_id":1689556908129832,"message_template_name":"confirmation","message_template_language":"pt_BR","reason":"NONE"}
        """)).Templates.Single();

        Assert.That(update, Is.EqualTo(new MetaWhatsAppTemplateUpdate("1689556908129832", "888", "confirmation", "pt_BR", "APPROVED", null)));
    }

    [Test]
    public async Task Other_fields_are_ignored_and_invalid_JSON_is_an_error()
    {
        var other = (await ReadAsync("account_update", "{}"));
        Assert.That((other.Messages.Count, other.Statuses.Count, other.Templates.Count), Is.EqualTo((0, 0, 0)));
        await Assert.ThrowsAsync<MetaWhatsAppException>(async () => await ReceiveAsync("{"u8.ToArray(), Sign("{"u8.ToArray())));
    }
}
