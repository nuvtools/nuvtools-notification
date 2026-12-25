using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta.Tests;

public class AccountTests
{
    [Test]
    public async Task Connecting_a_customer()
    {
        using var meta = new FakeMeta()
            .Answers("""{"access_token":"customer-token","token_type":"bearer"}""")
            .Answers("""{"success":true}""")
            .Answers("""{"success":true}""");
        var service = meta.Get<IMetaWhatsAppAccountService>();

        var token = await service.ExchangeCodeAsync("a/b");
        await service.SubscribeAsync(new MetaWhatsAppAccount("888") { AccessToken = token });
        await service.RegisterPhoneNumberAsync("123456", new ChatSender("999") { AccessToken = token });

        Assert.That(meta.Requests[0], Is.EqualTo(("GET", "https://graph.facebook.com/v26.0/oauth/access_token?client_id=app&client_secret=secret&code=a%2Fb", (string?)null, "")));
        Assert.That(meta.Requests[1], Is.EqualTo(("POST", "https://graph.facebook.com/v26.0/888/subscribed_apps", "customer-token", "")));
        Assert.That(meta.Requests[2], Is.EqualTo(("POST", "https://graph.facebook.com/v26.0/999/register", "customer-token", """{"messaging_product":"whatsapp","pin":"123456"}""")));
    }

    [Test]
    public async Task Template_is_created_with_its_samples()
    {
        using var meta = new FakeMeta().Answers("""{"id":"5","status":"PENDING","category":"UTILITY"}""");

        var created = await meta.Get<IMetaWhatsAppTemplateService>().CreateAsync(
            new MetaWhatsAppTemplateDefinition("confirmation", "pt_BR", MetaWhatsAppTemplateCategory.Utility, "Olá {{1}}, às {{2}}")
            {
                BodyExamples = [new("Maria"), new("10:00")],
                Buttons = [new(MetaWhatsAppTemplateButtonType.QuickReply, "Confirmar")]
            });

        Assert.That(created, Is.EqualTo(new MetaWhatsAppTemplateInfo("5", "confirmation", "pt_BR", "PENDING", "UTILITY")));
        Assert.That(meta.Requests[0].Url, Does.EndWith("/222/message_templates"));
        Assert.That(JsonNode.DeepEquals(meta.Body, JsonNode.Parse("""
        {"name":"confirmation","language":"pt_BR","category":"UTILITY","parameter_format":"positional","components":[
          {"type":"BODY","text":"Olá {{1}}, às {{2}}","example":{"body_text":[["Maria","10:00"]]}},
          {"type":"BUTTONS","buttons":[{"text":"Confirmar","type":"QUICK_REPLY"}]}]}
        """)), Is.True, meta.Body.ToJsonString());
    }

    [Test]
    public async Task Named_samples_use_the_named_format()
    {
        using var meta = new FakeMeta().Answers("""{"id":"5"}""");

        await meta.Get<IMetaWhatsAppTemplateService>().CreateAsync(
            new MetaWhatsAppTemplateDefinition("c", "pt_BR", MetaWhatsAppTemplateCategory.Utility, "Olá {{name}}") { BodyExamples = [new("Maria", "name")] });

        Assert.That(meta.Body["parameter_format"]!.ToString(), Is.EqualTo("named"));
        Assert.That(meta.Body["components"]![0]!["example"]!.ToJsonString(), Is.EqualTo("""{"body_text_named_params":[{"param_name":"name","example":"Maria"}]}"""));
    }

    [Test]
    public async Task Every_page_of_templates_is_listed()
    {
        using var meta = new FakeMeta()
            .Answers("""{"data":[{"id":"1","name":"a","language":"pt_BR","status":"APPROVED","category":"UTILITY"}],"paging":{"cursors":{"after":"X="},"next":"https://n"}}""")
            .Answers("""{"data":[{"id":"2","name":"b","language":"en","status":"REJECTED"}],"paging":{"cursors":{"after":"Y"}}}""");

        var templates = await meta.Get<IMetaWhatsAppTemplateService>().ListAsync();

        Assert.That(templates.Select(t => t.Id), Is.EqualTo(new[] { "1", "2" }));
        Assert.That(meta.Requests[1].Url, Does.EndWith("&after=X%3D"));
    }

    [Test]
    public async Task An_empty_identifier_does_not_delete_every_language()
    {
        using var meta = new FakeMeta();

        await Assert.ThrowsAsync<ArgumentException>(() => meta.Get<IMetaWhatsAppTemplateService>().DeleteAsync("a", " "));
        Assert.That(meta.Requests, Is.Empty);
    }
}
