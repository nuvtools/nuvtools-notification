using System.Security.Cryptography;
using System.Text;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi.Tests;

public class WebhookTests
{
    private FakeMeta _meta = null!;
    private IWhatsAppWebhookService _webhook = null!;

    [SetUp]
    public void SetUp()
    {
        _meta = new FakeMeta();
        _webhook = _meta.Get<IWhatsAppWebhookService>();
    }

    [TearDown]
    public void TearDown() => _meta.Dispose();

    private WhatsAppNotification Read(string field, string value) => _webhook.Read(Encoding.UTF8.GetBytes(
        $$"""{"object":"whatsapp_business_account","entry":[{"id":"888","changes":[{"field":"{{field}}","value":{{value}}}]}]}"""));

    [Test]
    public void Subscription_is_confirmed_only_with_the_right_token()
    {
        Assert.That(_webhook.ConfirmSubscription("subscribe", "verify", "42"), Is.EqualTo("42"));
        Assert.That(_webhook.ConfirmSubscription("subscribe", "other", "42"), Is.Null);
        Assert.That(_webhook.ConfirmSubscription("subscribe", null, "42"), Is.Null);
        Assert.That(_webhook.ConfirmSubscription("other", "verify", "42"), Is.Null);
    }

    [Test]
    public void A_missing_verify_token_never_matches_an_empty_one()
    {
        using var meta = new FakeMeta(("WebhookVerifyToken", ""));
        Assert.Throws<MetaWhatsAppException>(() => meta.Get<IWhatsAppWebhookService>().ConfirmSubscription("subscribe", "", "42"));
    }

    [Test]
    public void Signature_is_checked_over_the_exact_bytes()
    {
        var body = """{"a":"é"}"""u8.ToArray();
        var signature = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData("secret"u8, body));

        Assert.That(_webhook.IsValidRequest(signature, body), Is.True);
        Assert.That(_webhook.IsValidRequest(signature, """{"a":"e"}"""u8), Is.False);

        foreach (var invalid in new[] { null, "", "sha256=", "sha256=zz", signature[7..] })
            Assert.That(_webhook.IsValidRequest(invalid, body), Is.False, invalid);
    }

    [Test]
    public void Tapped_template_button()
    {
        var message = Read("messages", """
        {"messaging_product":"whatsapp","metadata":{"display_phone_number":"15550783881","phone_number_id":"999"},
         "contacts":[{"profile":{"name":"Maria"},"wa_id":"5511999998888","user_id":"BR.1"}],
         "messages":[{"context":{"from":"15550783881","id":"wamid.sent"},"from":"5511999998888","from_user_id":"BR.1","id":"wamid.in",
           "timestamp":"1750091045","type":"button","button":{"payload":"confirm-7","text":"Confirmar"}}]}
        """).Messages.Single();

        Assert.That((message.Id, message.SenderId, message.AccountId, message.Type, message.Text, message.ButtonId, message.ReplyToMessageId),
            Is.EqualTo(("wamid.in", "999", "888", "button", "Confirmar", "confirm-7", "wamid.sent")));
        Assert.That(message.From, Is.EqualTo(new WhatsAppContact { PhoneNumber = "+5511999998888", UserId = "BR.1", Name = "Maria" }));
        Assert.That(message.Timestamp, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1750091045)));
        Assert.That(message.From.ToRecipient().PhoneNumber, Is.EqualTo("+5511999998888"));
    }

    [Test]
    public void Tapped_reply_button_text_document_and_an_unknown_kind()
    {
        var messages = Read("messages", """
        {"metadata":{"phone_number_id":"999"},"messages":[
          {"from_user_id":"BR.1","id":"1","timestamp":"1","type":"interactive","interactive":{"type":"button_reply","button_reply":{"id":"yes","title":"Sim"}}},
          {"from":"5511","id":"2","timestamp":"1","type":"text","text":{"body":"Oi"}},
          {"from":"5511","id":"3","timestamp":"1","type":"document","document":{"id":"m1","mime_type":"application/pdf","filename":"a.pdf","caption":"Exame"}},
          {"from":"5511","id":"4","timestamp":"1","type":"contacts","contacts":[{"name":{}}]},
          {"from":"5511","id":"5","timestamp":"1","type":"unsupported","errors":[{"code":131051,"title":"Unsupported","error_data":{"details":"d"}}]}]}
        """).Messages;

        Assert.That((messages[0].ButtonId, messages[0].Text), Is.EqualTo(("yes", "Sim")));
        Assert.That(messages[0].From.ToRecipient().UserId, Is.EqualTo("BR.1"));
        Assert.That(messages[1].Text, Is.EqualTo("Oi"));
        Assert.That(messages[2].Media, Is.EqualTo(new WhatsAppReceivedMedia("m1", "application/pdf", "a.pdf")));
        Assert.That(messages[2].Text, Is.EqualTo("Exame"));
        Assert.That((messages[3].Type, messages[3].Text), Is.EqualTo(("contacts", (string?)null)));
        Assert.That(messages[4].Errors, Is.EqualTo(new[] { new WhatsAppError(131051, "Unsupported", "d") }));
    }

    [Test]
    public void Delivery_statuses()
    {
        var statuses = Read("messages", """
        {"metadata":{"phone_number_id":"999"},"statuses":[
          {"id":"wamid.1","status":"delivered","timestamp":"1750091045","recipient_id":"5511","biz_opaque_callback_data":"appointment-7"},
          {"id":"wamid.2","status":"failed","timestamp":"1750091045","errors":[{"code":131026,"title":"Undeliverable","error_data":{"details":"d"}}]},
          {"id":"wamid.3","status":"something_new","timestamp":"1750091045"}]}
        """).Statuses;

        Assert.That(statuses.Select(s => s.Status), Is.EqualTo(new[] { WhatsAppMessageStatus.Delivered, WhatsAppMessageStatus.Failed, WhatsAppMessageStatus.Unknown }));
        Assert.That(statuses[0].CallbackData, Is.EqualTo("appointment-7"));
        Assert.That(statuses[1].Errors.Single().Code, Is.EqualTo(131026));
    }

    [Test]
    public void Template_status_with_a_numeric_identifier()
    {
        var update = Read("message_template_status_update", """
        {"event":"APPROVED","message_template_id":1689556908129832,"message_template_name":"confirmation","message_template_language":"pt_BR","reason":"NONE"}
        """).Templates.Single();

        Assert.That(update, Is.EqualTo(new WhatsAppTemplateUpdate("1689556908129832", "888", "confirmation", "pt_BR", "APPROVED", null)));
    }

    [Test]
    public void Other_fields_are_ignored_and_invalid_JSON_is_an_error()
    {
        var other = Read("account_update", "{}");
        Assert.That((other.Messages.Count, other.Statuses.Count, other.Templates.Count), Is.EqualTo((0, 0, 0)));
        Assert.Throws<MetaWhatsAppException>(() => _webhook.Read("{"u8.ToArray()));
    }
}
