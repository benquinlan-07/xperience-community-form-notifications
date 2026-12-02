using System.Net.Mail;
using CMS.EmailEngine;
using CMS.EmailLibrary;
using CMS.OnlineForms;
using XperienceCommunity.FormNotifications.Models;
using XperienceCommunity.FormNotifications.Services;

namespace XperienceCommunity.FormNotifications.UITests.Core;

public class FormNotificationEmailServiceTests
{
    [Test]
    public void CreateAttachment_UsesConfiguredBizFormFilesFolder()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var systemFileName = $"{Guid.NewGuid():N}.txt";
        File.WriteAllText(Path.Combine(directory, systemFileName), "attachment content");
        var uploadFile = new BizFormUploadFile
        {
            SystemFileName = systemFileName,
            OriginalFileName = "original.txt"
        };

        try
        {
            using var attachment = FormNotificationEmailService.CreateAttachment(
                directory + Path.DirectorySeparatorChar,
                uploadFile);

            Assert.Multiple(() =>
            {
                Assert.That(attachment.Name, Is.EqualTo("original.txt"));
                Assert.That(new StreamReader(attachment.ContentStream).ReadToEnd(), Is.EqualTo("attachment content"));
            });
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Test]
    public async Task ApplyMessageHandlers_ExecutesHandlersInRegistrationOrder()
    {
        var formNotification = new FormNotificationInfo();
        var originalMessage = new EmailMessage { Subject = "Original" };
        var handlers = new IFormNotificationEmailMessageHandler[]
        {
            new AppendingHandler(" first"),
            new AppendingHandler(" second")
        };

        var transformed = await FormNotificationEmailService.ApplyMessageHandlers(
            handlers,
            originalMessage,
            formNotification,
            null,
            null!,
            true);

        Assert.That(transformed.Subject, Is.EqualTo("Original first second"));
    }

    private sealed class AppendingHandler(string suffix) : IFormNotificationEmailMessageHandler
    {
        public Task<EmailMessage> TransformEmailMessageAsync(
            EmailMessage emailMessage,
            FormNotificationInfo formNotification,
            EmailConfigurationInfo emailConfiguration,
            BizFormItem bizFormItem,
            bool isAutoresponder)
        {
            emailMessage.Subject += suffix;
            return Task.FromResult(emailMessage);
        }
    }
}
