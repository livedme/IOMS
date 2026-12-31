using Microsoft.Extensions.Localization;
using MudBlazor;
using TradeFlow.Web.Localization;
using TradeFlow.Web.Resources;
namespace TradeFlow.Web.Components.Shared
{

    public static class ConfirmDialogHelper
    {
        public static async Task<bool> ConfirmAsync(IDialogService svc, string title, string message)
        {
            var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.Title, title },
            { x => x.Message, message }
        };
            var dialog = await svc.ShowAsync<ConfirmDialog>(title, parameters,
                new DialogOptions { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true });
            var result = await dialog.Result;
            return result is { Canceled: false };
        }

        public static async Task<bool> ConfirmDeleteAsync(IDialogService svc, string itemName)
            => await ConfirmAsync(svc, "Confirm Delete",
                $"Are you sure you want to delete \"{itemName}\"? This action cannot be undone.");

        public static async Task<bool> ConfirmDeleteAsync(IDialogService svc, string itemName, AppLocalizer loc)
            => await ConfirmAsync(svc, loc["Txt_ConfirmDelete"],
                string.Format(loc["Txt_ConfirmDeleteItem"], itemName));
    }
}