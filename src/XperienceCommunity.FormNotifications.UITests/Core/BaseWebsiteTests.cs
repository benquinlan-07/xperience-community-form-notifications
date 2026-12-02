using OpenQA.Selenium;
using XperienceCommunity.FormNotifications.UITests.Helpers;

namespace XperienceCommunity.FormNotifications.UITests.Core
{
    public class BaseWebsiteTests : UITestBase
    {
        [SetUp]
        public void Setup()
        {
            SetupDriver();
        }

        [Test]
        public void Website_Did_Start()
        {
            NavigationHelpers.GoToHomepage(WebDriver);
            var heading = WebDriver.FindElement(By.CssSelector("main h1"));
            Assert.That(heading.Text, Is.EqualTo("Roasted with care, poured with joy."));
        }

        [Test]
        public void Can_Access_Admin()
        {
            NavigationHelpers.SignInToAdmin(WebDriver);
            var menuElement = WebDriver.FindElement(By.CssSelector("[data-testid=application-menu]"));
            Assert.That(menuElement, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            TearDownDriver();
        }
    }
}
