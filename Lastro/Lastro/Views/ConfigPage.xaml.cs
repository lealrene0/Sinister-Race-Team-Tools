using Lastro.ViewModels;

namespace Lastro.Views;

public partial class ConfigPage : ContentPage
{
    readonly ConfigViewModel _vm;

    public ConfigPage(ConfigViewModel vm)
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
