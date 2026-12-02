using CMS.DataEngine;
using CMS.Helpers;
using Kentico.Xperience.Admin.Base;
using Kentico.Xperience.Admin.DigitalMarketing.UIPages;
using System.Linq;
using System.Threading.Tasks;
using CMS.DataEngine.Query;
using XperienceCommunity.FormNotifications.Models;
using XperienceCommunity.FormNotifications.UI;

[assembly: UIPage(typeof(FormsWorkspace), "email-templates", typeof(FormEmailTemplateListingPage), "Email templates", TemplateNames.LISTING, 500, Icon = "xp-message")]
[assembly: UIPage(typeof(FormEmailTemplateListingPage), PageParameterConstants.PARAMETERIZED_SLUG, typeof(FormEmailTemplateEditSection), "Edit", TemplateNames.SECTION_LAYOUT, UIPageOrder.NoOrder)]

namespace XperienceCommunity.FormNotifications.UI;

public class FormEmailTemplateEditSection : EditSectionPage<FormEmailTemplateInfo>
{
}

public class FormEmailTemplateListingPage : ListingPage
{
    private readonly IInfoProvider<FormEmailTemplateInfo> _formEmailTemplateInfoProvider;
    private readonly IInfoProvider<FormNotificationInfo> _formNotificationInfoProvider;

    public FormEmailTemplateListingPage(IInfoProvider<FormEmailTemplateInfo> formEmailTemplateInfoProvider,
        IInfoProvider<FormNotificationInfo> formNotificationInfoProvider)
    {
        _formEmailTemplateInfoProvider = formEmailTemplateInfoProvider;
        _formNotificationInfoProvider = formNotificationInfoProvider;
    }

    protected override string ObjectType => FormEmailTemplateInfo.OBJECT_TYPE;

    [PageParameter(typeof(IntPageModelBinder), typeof(FormsWorkspace))]
    public int WorkspaceId { get; set; }

    public override Task ConfigurePage()
    {
        PageConfiguration.ColumnConfigurations
            .AddColumn(nameof(FormEmailTemplateInfo.FormEmailTemplateDisplayName), "Name")
            .AddColumn(nameof(FormEmailTemplateInfo.FormEmailTemplateSubject), "Default subject")
            .AddColumn(nameof(FormEmailTemplateInfo.FormEmailTemplateSender), "Sender");

        var pageParameters = new PageParameterValues
        {
            { typeof(FormsWorkspace), WorkspaceId }
        };

        PageConfiguration.HeaderActions.AddLink<FormEmailTemplateCreate>(
            "New form email template",
            parameters: pageParameters);
        PageConfiguration.AddEditRowAction<FormEmailTemplateEdit>(parameters: pageParameters);

        PageConfiguration.TableActions.AddDeleteAction("Delete");

        return base.ConfigurePage();
    }

    [PageCommand]
    public override async Task<ICommandResponse<RowActionResult>> Delete(int id)
    {
        var formEmailTemplate = _formEmailTemplateInfoProvider.Get()
            .WhereEquals(nameof(FormEmailTemplateInfo.FormEmailTemplateId), id)
            .TypedResult
            .FirstOrDefault();

        if (formEmailTemplate != null)
        {
            var countFormsInUse = await _formNotificationInfoProvider.Get()
                .Where(where => where
                    .WhereEquals(nameof(FormNotificationInfo.FormNotificationEmailAutoresponderEmailTemplate), formEmailTemplate.FormEmailTemplateName)
                    .Or()
                    .WhereEquals(nameof(FormNotificationInfo.FormNotificationEmailNotificationEmailTemplate), formEmailTemplate.FormEmailTemplateName))
                .GetCountAsync();

            if (countFormsInUse > 0)
            {
                return ResponseFrom(new RowActionResult(false, false))
                    .AddWarningMessage($"Could not delete as template is in use on {countFormsInUse} forms");
            }

            await _formEmailTemplateInfoProvider.DeleteAsync(formEmailTemplate);
        }

        return ResponseFrom(new RowActionResult(true, RefetchAllOnDelete))
            .AddSuccessMessage("Form email template was deleted");
    }
}