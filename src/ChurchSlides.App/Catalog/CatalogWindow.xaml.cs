using System.Windows;

namespace ChurchSlides.App.Catalog;

/// <summary>The Catalog (C2.4 decision 2): a normal window, one at a time, usable while presenting.</summary>
public partial class CatalogWindow : Window
{
    private readonly CatalogViewModel vm;

    public CatalogWindow(CatalogViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;
        SearchView.Chosen += () => vm.EditCommand.Execute(null);
        vm.CategoriesRequested += OpenCategories;
        vm.NewFromTextRequested += OpenNewFromText;
        vm.ImportFreeShowRequested += OpenImportFreeShow;
        Loaded += async (_, _) =>
        {
            SearchView.FocusBox();
            await vm.LoadUsageAsync(); // CAT-009: the usage columns fill in when read
        };
        Closed += (_, _) =>
        {
            vm.CategoriesRequested -= OpenCategories;
            vm.NewFromTextRequested -= OpenNewFromText;
            vm.ImportFreeShowRequested -= OpenImportFreeShow;
        };
    }

    public CatalogViewModel ViewModel => vm;

    private void OpenNewFromText(NewShowFromTextViewModel dialog) => new NewShowFromTextWindow(dialog) { Owner = this }.ShowDialog();

    private void OpenImportFreeShow(FreeShowImportViewModel dialog) => new FreeShowImportWindow(dialog) { Owner = this }.ShowDialog();

    /// <summary>The Categories dialog, following Library changes while it is open.</summary>
    private void OpenCategories()
    {
        var categories = vm.NewCategories();
        void Refresh() => categories.Refresh();
        vm.Refreshed += Refresh;
        try
        {
            new CategoriesWindow(categories) { Owner = this }.ShowDialog();
        }
        finally
        {
            vm.Refreshed -= Refresh;
        }
    }
}
