using Kentico.Xperience.Admin.Base.FormAnnotations;
using XperienceCommunity.FormNotifications.RichTextEditor;
using XperienceCommunity.FormNotifications.UI;

namespace XperienceCommunity.FormNotifications.UITests.Core;

public class FormNotificationRichTextConfigurationTests
{
    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderMessage))]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationMessage))]
    public void InlineMessage_Uses_FormNotification_RichTextConfiguration(string propertyName)
    {
        var property = typeof(FormNotificationEditPage.EditModel).GetProperty(propertyName);
        var attribute = property?.GetCustomAttributes(typeof(RichTextEditorComponentAttribute), true)
            .OfType<RichTextEditorComponentAttribute>()
            .Single();

        Assert.That(attribute?.ConfigurationName, Is.EqualTo(FormNotificationRichTextEditorConfiguration.IDENTIFIER));
    }

    [Test]
    public void InlineMessage_RichTextConfiguration_IsEmbedded()
    {
        var resourceNames = typeof(FormNotificationRichTextEditorConfiguration).Assembly.GetManifestResourceNames();

        Assert.That(resourceNames, Does.Contain(
            "XperienceCommunity.FormNotifications.RichTextEditor.FormNotificationRichTextEditorConfiguration.json"));
    }

    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderRecipientEmailField), "Recipient email field")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderEmailSource), "Email source")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderEmailChannelConfiguration), "Email")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderTemplate), "Email template")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.AutoresponderMessage), "Message")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationRecipient), "Recipients")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationEmailSource), "Email source")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationEmailChannelConfiguration), "Email")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationTemplate), "Email template")]
    [TestCase(nameof(FormNotificationEditPage.EditModel.NotificationMessage), "Message")]
    public void RequiredValidation_Uses_ActualFieldName(string propertyName, string expectedFieldName)
    {
        var property = typeof(FormNotificationEditPage.EditModel).GetProperty(propertyName);
        var validationAttribute = property?.GetCustomAttributes(true).Single(attribute =>
            attribute.GetType().Name == "RequiredIfTrueValidationRuleAttribute");
        var fieldNameProperty = validationAttribute?.GetType().GetProperty("FieldName");

        Assert.That(fieldNameProperty?.GetValue(validationAttribute), Is.EqualTo(expectedFieldName));
    }
}
