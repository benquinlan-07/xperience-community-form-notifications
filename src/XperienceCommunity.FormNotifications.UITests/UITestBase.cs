using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace XperienceCommunity.FormNotifications.UITests;

public abstract class UITestBase
{
    protected WebDriver WebDriver { get; private set; } = null!;
    protected string DownloadsDirectory { get; private set; } = null!;

    protected void SetupDriver()
    {
        // Define the desired download path
        DownloadsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Downloads"); // Change this to your preferred path

        if (Directory.Exists(DownloadsDirectory))
            Directory.Delete(DownloadsDirectory, true);

        Directory.CreateDirectory(DownloadsDirectory);

        var chromeOptions = new ChromeOptions();

        // Add the preferences to EdgeOptions
        chromeOptions.AddUserProfilePreference("download.default_directory", DownloadsDirectory);

        var service = ChromeDriverService.CreateDefaultService(AppDomain.CurrentDomain.BaseDirectory);
        WebDriver = new ChromeDriver(service, chromeOptions);

        WebDriver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(Constants.DefaultImplicitWaitTimeSeconds);
    }

    protected void TearDownDriver()
    {
        if (WebDriver != null)
        {
            WebDriver.Quit();
            WebDriver.Dispose();
        }
    }
}
