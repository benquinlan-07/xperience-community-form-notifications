using Kentico.Xperience.Admin.Base.Forms;
using XperienceCommunity.FormNotifications.RichTextEditor;

[assembly: RegisterRichTextEditorConfiguration(
    FormNotificationRichTextEditorConfiguration.IDENTIFIER,
    typeof(FormNotificationRichTextEditorConfiguration),
    FormNotificationRichTextEditorConfiguration.DISPLAY_NAME)]

namespace XperienceCommunity.FormNotifications.RichTextEditor;

public class FormNotificationRichTextEditorConfiguration : RichTextEditorConfiguration
{
    private const string CONFIGURATION_PATH = @"RichTextEditor\FormNotificationRichTextEditorConfiguration.json";

    public const string IDENTIFIER = "XperienceCommunity.FormNotifications.InlineMessage";
    public const string DISPLAY_NAME = "Form notifications inline message";

    public FormNotificationRichTextEditorConfiguration()
        : base(CONFIGURATION_PATH)
    {
    }
}
