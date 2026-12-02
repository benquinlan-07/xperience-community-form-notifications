using Microsoft.Data.SqlClient;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System.Text.RegularExpressions;
using XperienceCommunity.FormNotifications.UITests.Helpers;

namespace XperienceCommunity.FormNotifications.UITests.Core;

public class FormNotificationAdminTests : UITestBase
{
    private const string ConnectionString = "Server=localhost;Database=DancingGoat-31.11.0;Integrated Security=True;TrustServerCertificate=True;";

    [SetUp]
    public void Setup()
    {
        SetupDriver();
        NavigationHelpers.SignInToAdmin(WebDriver);
    }

    [Test]
    public void InlineMessage_Uses_Email_RichTextToolbar()
    {
        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/list/1/builder/emails");

        var enabledCheckbox = WebDriver.FindByAttribute("data-testid", "AutoresponderEnabledCheckbox");
        ((IJavaScriptExecutor)WebDriver).ExecuteScript("arguments[0].click();", enabledCheckbox);
        WebDriver.FindByAttribute("data-testid", "AutoresponderEmailSource").Click();
        WebDriver.FindElement(By.XPath("//div[@role='button' and normalize-space()='Inline message']")).Click();

        string[] expectedToolbarButtons =
        [
            "paragraphFormatButton",
            "boldButton",
            "italicButton",
            "underlineButton",
            "alignButton",
            "formatOLButton",
            "formatULButton",
            "insertLinkDropDownButton"
        ];

        foreach (var buttonTestId in expectedToolbarButtons)
            Assert.That(WebDriver.FindByAttribute("data-testid", buttonTestId), Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                WebDriver.FindElement(By.XPath("//*[normalize-space()=\"The 'Email template' field is required.\"]")),
                Is.Not.Null);
            Assert.That(
                WebDriver.FindElement(By.XPath("//*[normalize-space()=\"The 'Message' field is required.\"]")),
                Is.Not.Null);
        });
    }

    [Test]
    public async Task FormNotification_Workflow_SendsInlineAndChannelEmails()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var templateName = $"Integration {suffix}";
        var autoresponderAddress = $"autoresponder-{suffix}@example.test";
        var notificationAddress = $"notification-{suffix}@example.test";
        var templateServiceDomain = "localhost:53370";

        CreateTemplate(templateName, templateServiceDomain);
        await ConfigureInlineNotifications(templateName, autoresponderAddress, notificationAddress, suffix);

        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/email-templates");
        var usedTemplateRow = FindTableRow(templateName);
        usedTemplateRow.FindElement(By.CssSelector("[data-testid='button-Delete']")).Click();

        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(10));
        var confirmation = WebDriver.FindElements(By.CssSelector("[data-testid='confirm-action']"));
        if (confirmation.Count > 0)
            confirmation[0].Click();

        wait.Until(driver => driver.PageSource.Contains("Could not delete as template is in use"));

        var inlineSubmissionName = $"Inline<script>{suffix[..8]}";
        SubmitContactForm(inlineSubmissionName, autoresponderAddress);
        var inlineEmails = await GetEmails(autoresponderAddress);

        Assert.Multiple(() =>
        {
            Assert.That(inlineEmails, Has.Count.EqualTo(1));
            Assert.That(inlineEmails[0].From, Is.EqualTo("noreply@example.test"));
            Assert.That(inlineEmails[0].Subject, Is.EqualTo($"Autoresponder {System.Net.WebUtility.HtmlEncode(inlineSubmissionName)}"));
            Assert.That(inlineEmails[0].EmailConfigurationId, Is.Null);
            Assert.That(inlineEmails[0].Body, Does.Contain("http://localhost:53370/contacts"));
            Assert.That(inlineEmails[0].Body, Does.Contain(System.Net.WebUtility.HtmlEncode(inlineSubmissionName)));
            Assert.That(inlineEmails[0].Body, Does.Not.Contain("<script>"));
        });

        var inlineNotificationEmails = await GetEmails(notificationAddress);
        Assert.Multiple(() =>
        {
            Assert.That(inlineNotificationEmails, Has.Count.EqualTo(1));
            Assert.That(inlineNotificationEmails[0].EmailConfigurationId, Is.Null);
            Assert.That(inlineNotificationEmails[0].Body, Does.Contain("http://localhost:53370/contacts"));
        });

        await ConfigureChannelNotifications();
        var channelSubmissionName = $"Channel{suffix[..8]}";
        var channelAutoresponderAddress = $"channel-{suffix}@example.test";
        SubmitContactForm(channelSubmissionName, channelAutoresponderAddress);

        var channelEmails = await GetEmails(channelAutoresponderAddress);
        var channelNotificationEmails = await GetEmails(notificationAddress);
        Assert.Multiple(() =>
        {
            Assert.That(channelEmails, Has.Count.EqualTo(1));
            Assert.That(channelEmails[0].EmailConfigurationId, Is.EqualTo(1));
            Assert.That(channelNotificationEmails, Has.Count.EqualTo(2));
            Assert.That(channelNotificationEmails[1].EmailConfigurationId, Is.EqualTo(1));
        });

        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/email-templates");
        FindTableRow(templateName).FindElement(By.CssSelector("[data-testid='button-Delete']")).Click();

        var confirmButtons = WebDriver.FindElements(By.CssSelector("[data-testid='confirm-action']"));
        if (confirmButtons.Count > 0)
            confirmButtons[0].Click();

        wait.Until(driver => driver.FindElements(By.CssSelector($"[title='{templateName}']")).Count == 0);
    }

    private void CreateTemplate(string templateName, string serviceDomain)
    {
        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/email-templates");
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(driver =>
        {
            driver.FindElement(By.CssSelector("a[href$='/email-templates/create']")).Click();
            return true;
        });

        SetInput("DisplayName", templateName);
        SetInput("Subject", "Integration subject {% UserFirstName %}");
        SetInput("Sender", "noreply@example.test");
        SetInput("ServiceDomain", serviceDomain);

        var source = WebDriver.FindElement(By.CssSelector("[role='textbox']"));
        source.Click();
        source.SendKeys("<a href=\"/contacts\">Contact</a>{% message %}");

        ClickButton("SAVE");
        wait.Until(driver => Regex.IsMatch(driver.Url, @"/admin/forms/3/email-templates/\d+/edit$"));

        SetInput("Subject", "Autoresponder {% UserFirstName %}");
        ClickButton("SAVE");
    }

    private async Task ConfigureInlineNotifications(string templateName, string _, string notificationAddress, string suffix)
    {
        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/list/2/builder/emails");
        SetCheckbox("AutoresponderEnabledCheckbox", true);
        SelectOption("AutoresponderRecipientEmailField", "Email");
        SelectOption("AutoresponderEmailSource", "Inline message");
        SelectOption("AutoresponderTemplate", templateName);
        SetInput("AutoresponderSubject", "Autoresponder {% UserFirstName %}");
        SetRichText("AutoresponderMessage", "<p>Hello {% UserFirstName %} {% FormData %}</p>");
        SetCheckbox("AutoresponderIncludeAttachmentsCheckbox", true);

        SetCheckbox("NotificationEnabledCheckbox", true);
        SetInput("NotificationRecipient", notificationAddress);
        SelectOption("NotificationEmailSource", "Inline message");
        SelectOption("NotificationTemplate", templateName);
        SetInput("NotificationSubject", "Notification {% UserFirstName %}");
        SetRichText("NotificationMessage", "<p>Request " + suffix[..8] + " {% FormData %}</p>");
        SetCheckbox("NotificationIncludeAttachmentsCheckbox", true);
        ClickButton("SAVE");

        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.Until(driver => !driver.Url.EndsWith("/builder/emails", StringComparison.OrdinalIgnoreCase));

        var configuration = await GetNotificationConfiguration();
        Assert.Multiple(() =>
        {
            Assert.That(configuration.AutoresponderTemplate, Is.EqualTo(templateName.Replace(" ", string.Empty)));
            Assert.That(configuration.NotificationTemplate, Is.EqualTo(templateName.Replace(" ", string.Empty)));
            Assert.That(configuration.NotificationRecipient, Is.EqualTo(notificationAddress));
        });
    }

    private async Task ConfigureChannelNotifications()
    {
        NavigationHelpers.GoToPath(WebDriver, "/admin/forms/3/list/2/builder/emails");
        SelectOption("AutoresponderEmailSource", "Email channel");
        SelectEmail("Dancing Goat Autoresponder", 0);

        SelectOption("NotificationEmailSource", "Email channel");
        SelectEmail("Dancing Goat Autoresponder", 1);
        ClickButton("SAVE");

        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.Until(driver => !driver.Url.EndsWith("/builder/emails", StringComparison.OrdinalIgnoreCase));

        var configuration = await GetNotificationConfiguration();
        Assert.Multiple(() =>
        {
            Assert.That(configuration.AutoresponderChannelId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(configuration.NotificationChannelId, Is.Not.EqualTo(Guid.Empty));
        });
    }

    private void SelectEmail(string emailName, int selectorIndex)
    {
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(driver =>
        {
            var selectExistingButtons = driver.FindElements(By.CssSelector("button, [role='button']"))
                .Where(element => element.Text.Trim().Equals("SELECT EXISTING", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (selectExistingButtons.Length <= selectorIndex)
                return false;

            selectExistingButtons[selectorIndex].Click();
            return true;
        });
        var emailSelector = wait.Until(driver =>
        {
            var selectors = driver.FindElements(By.CssSelector("[data-testid='SelectEmail']"));
            return selectors.Count > 0 && selectors[^1].Displayed ? selectors[^1] : null;
        });
        var emailChannelDropdowns = emailSelector.FindElements(By.CssSelector("[role='combobox']"));
        var emailRows = emailSelector.FindElements(By.XPath($".//div[@role='cell' and normalize-space()='{emailName}']/ancestor::*[@data-testid='table-row']"));
        if (emailRows.Count == 0)
        {
            emailChannelDropdowns[^1].Click();
            WebDriver.FindElement(By.XPath("//div[@role='button' and normalize-space()='Dancing Goat Emails']")).Click();
        }

        var row = wait.Until(driver =>
        {
            var currentSelector = driver.FindElements(By.CssSelector("[data-testid='SelectEmail']")).Last();
            return currentSelector
                .FindElements(By.XPath($".//div[@role='cell' and normalize-space()='{emailName}']/ancestor::*[@data-testid='table-row']"))
                .LastOrDefault();
        });
        var selectionButton = row.FindElement(By.CssSelector("button[class*='table-row-select']"));
        ((IJavaScriptExecutor)WebDriver).ExecuteScript("arguments[0].click();", selectionButton);
        ClickButton("SELECT");
        wait.Until(driver => driver.FindElements(By.CssSelector("[data-testid='SelectEmail']")).All(element => !element.Displayed));
    }

    private void SubmitContactForm(string firstName, string email)
    {
        NavigationHelpers.GoToPath(WebDriver, "/contacts");
        var inputs = WebDriver.FindElements(By.CssSelector("form input[type='text']"));
        inputs[0].SendKeys(firstName);
        inputs[1].SendKeys("Tester");
        WebDriver.FindElement(By.CssSelector("form input[type='email']")).SendKeys(email);
        WebDriver.FindElement(By.CssSelector("form textarea")).SendKeys("Please resolve /contacts");
        WebDriver.FindElement(By.CssSelector("form input[type='submit'], form button[type='submit']")).Click();
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.Until(driver => driver.FindElement(By.TagName("main")).Text.Contains("Thanks!"));
    }

    private IWebElement FindTableRow(string title) =>
        WebDriver.FindElement(By.XPath($"//*[@title='{title}']/ancestor::*[@data-testid='table-row']"));

    private void SelectOption(string testId, string optionText)
    {
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(driver =>
        {
            driver.FindElement(By.CssSelector($"[data-testid='{testId}']")).Click();
            return true;
        });
        wait.Until(driver =>
        {
            var option = driver.FindElements(By.XPath($"//div[@role='button' and normalize-space()='{optionText}']")).LastOrDefault();
            if (option == null)
                return false;

            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", option);
            return true;
        });
    }

    private void SetCheckbox(string testId, bool isChecked)
    {
        var checkbox = WebDriver.FindByAttribute("data-testid", testId);
        ((IJavaScriptExecutor)WebDriver).ExecuteScript("if (arguments[0].checked !== arguments[1]) arguments[0].click();", checkbox, isChecked);
    }

    private void SetInput(string testId, string value)
    {
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(driver =>
        {
            var input = driver.FindElement(By.CssSelector($"[data-testid='{testId}']"));
            input.Click();
            input.SendKeys(Keys.Control + "a");
            input.SendKeys(value);
            return true;
        });
    }

    private void SetRichText(string testId, string html)
    {
        var editor = WebDriver.FindByAttribute("data-testid", testId);
        ((IJavaScriptExecutor)WebDriver).ExecuteScript(
            "arguments[0].innerHTML = arguments[1]; arguments[0].dispatchEvent(new InputEvent('input', { bubbles: true, inputType: 'insertText' }));",
            editor,
            html);
    }

    private void ClickButton(string text)
    {
        var wait = new WebDriverWait(WebDriver, TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds));
        wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        wait.Until(driver =>
        {
            var button = driver.FindElements(By.CssSelector("button, [role='button']"))
                .FirstOrDefault(button => button.Text.Trim().Equals(text, StringComparison.OrdinalIgnoreCase));
            if (button == null)
                return false;

            button.Click();
            return true;
        });
    }

    private static async Task<List<QueuedEmail>> GetEmails(string recipient)
    {
        var emails = new List<QueuedEmail>();

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EmailFrom, EmailTo, EmailSubject, EmailBody, EmailEmailConfigurationID
            FROM CMS_Email
            WHERE EmailTo = @recipient
            ORDER BY EmailID
            """;
        command.Parameters.AddWithValue("@recipient", recipient);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            emails.Add(new QueuedEmail(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)));
        }

        return emails;
    }

    private static async Task<NotificationConfiguration> GetNotificationConfiguration()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                FormNotificationEmailAutoresponderEmailTemplate,
                FormNotificationEmailNotificationEmailTemplate,
                FormNotificationEmailNotificationRecipient,
                FormNotificationEmailAutoresponderTemplate,
                FormNotificationEmailNotificationTemplate
            FROM XPCM_FormNotification
            WHERE FormNotificationFormId = 2
            """;

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new InvalidOperationException("Form notification configuration was not persisted.");

        return new NotificationConfiguration(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetGuid(3),
            reader.GetGuid(4));
    }

    private sealed record NotificationConfiguration(
        string AutoresponderTemplate,
        string NotificationTemplate,
        string NotificationRecipient,
        Guid AutoresponderChannelId,
        Guid NotificationChannelId);

    private sealed record QueuedEmail(string From, string To, string Subject, string Body, int? EmailConfigurationId);

    [TearDown]
    public void TearDown()
    {
        TearDownDriver();
    }
}
