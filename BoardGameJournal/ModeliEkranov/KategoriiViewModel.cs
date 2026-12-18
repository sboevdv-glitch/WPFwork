using System.Collections.ObjectModel;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>Справочник категорий: список, создание, переименование и удаление.</summary>
public partial class KategoriiViewModel : BazovayaViewModel
{
    private readonly KategoriiService _categoryService;
    private readonly IDialogiService _dialogService;

    // null означает создание новой категории, число - переименование существующей.
    private int? _editingId;

    public KategoriiViewModel(KategoriiService categoryService, IDialogiService dialogService)
    {
        _categoryService = categoryService;
        _dialogService = dialogService;
    }

    public ObservableCollection<VariantKategorii> Categories { get; } = new();

    [ObservableProperty]
    private VariantKategorii? _selectedCategory;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorHeading = "Новая категория";

    [ObservableProperty]
    private string _formName = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasCategories => Categories.Count > 0;

    public bool HasNoCategories => Categories.Count == 0;

    public Task InitializeAsync() => LoadAsync();

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    [RelayCommand]
    private void NewCategory()
    {
        _editingId = null;
        EditorHeading = "Новая категория";
        FormName = string.Empty;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanEditCategory))]
    private void EditCategory()
    {
        if (SelectedCategory is null)
        {
            return;
        }

        _editingId = SelectedCategory.Id;
        EditorHeading = "Переименование категории";
        FormName = SelectedCategory.Name;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void EditCategoryItem(VariantKategorii? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedCategory = item;
        EditCategory();
    }

    [RelayCommand]
    private async Task SaveCategoryAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            int savedId;
            if (_editingId is int id)
            {
                await _categoryService.RenameAsync(id, FormName);
                savedId = id;
            }
            else
            {
                savedId = await _categoryService.CreateAsync(FormName);
            }

            // После сохранения перечитываем список и оставляем выделенной эту категорию.
            IsEditorOpen = false;
            await LoadAsync();
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == savedId) ?? SelectedCategory;
        }
        catch (OshibkaProverki ex)
        {
            ErrorMessage = FormatErrors(ex.Errors);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditorOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task DeleteCategoryAsync(VariantKategorii? item)
    {
        var category = item ?? SelectedCategory;
        if (category is null)
        {
            return;
        }

        // Удаление подтверждается всегда, даже если категория пустая.
        var confirmed = _dialogService.Confirm(
            "Удаление категории",
            $"Удалить категорию «{category.Name}»?\nУдаление возможно только для категории без игр.");

        if (!confirmed)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            await _categoryService.DeleteAsync(category.Id);
            await LoadAsync();
        }
        catch (OshibkaProverki ex)
        {
            ErrorMessage = FormatErrors(ex.Errors);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Перечитывает список, сохраняя выделение, если категория ещё существует.
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var selectedId = SelectedCategory?.Id;
            var items = await _categoryService.GetAllAsync();

            Categories.Clear();
            foreach (var item in items)
            {
                Categories.Add(item);
            }

            SelectedCategory = Categories.FirstOrDefault(c => c.Id == selectedId);
            OnPropertyChanged(nameof(HasCategories));
            OnPropertyChanged(nameof(HasNoCategories));
            EditCategoryCommand.NotifyCanExecuteChanged();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanEditCategory() => SelectedCategory is not null;

    partial void OnSelectedCategoryChanged(VariantKategorii? value)
    {
        EditCategoryCommand.NotifyCanExecuteChanged();
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    private static string FormatErrors(IEnumerable<string> errors)
    {
        return string.Join(Environment.NewLine, errors.Select(e => "• " + e));
    }
}
