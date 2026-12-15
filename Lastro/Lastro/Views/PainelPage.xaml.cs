using Lastro.ViewModels;

namespace Lastro.Views;

public partial class PainelPage : ContentPage
{
    readonly PainelViewModel _vm;

    public PainelPage(PainelViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }
}
