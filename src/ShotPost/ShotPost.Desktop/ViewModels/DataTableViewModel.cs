using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShotPost.Services;

namespace ShotPost.ViewModels;

/// <summary>A single field (property) of a table that can be sent.</summary>
public partial class FieldOptionViewModel(string name, bool isRequired) : ViewModelBase
{
    public string Name { get; } = name;

    /// <summary>Key field: always sent and cannot be deselected.</summary>
    public bool IsRequired { get; } = isRequired;

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = true;
}

/// <summary>A table (Scheiben, Serien, Treffer) with its field selection.</summary>
public partial class DataTableViewModel : ViewModelBase
{
    public DataTableViewModel(string title, string description, Type modelType)
    {
        Title = title;
        Description = description;
        ModelType = modelType;
        Fields = PayloadBuilder
            .GetFieldNames(modelType)
            .Select(n => new FieldOptionViewModel(n, PayloadBuilder.IsKeyField(modelType, n)))
            .ToList();

        foreach (var field in Fields)
            field.PropertyChanged += (_, _) => OnChanged();
    }

    public string Title { get; }
    public string Description { get; }
    public Type ModelType { get; }
    public IReadOnlyList<FieldOptionViewModel> Fields { get; }

    /// <summary>Raised when the selection changes.</summary>
    public event Action? Changed;

    /// <summary>Whether the table is sent at all.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    public string Summary => $"{Fields.Count(f => f.IsSelected)} von {Fields.Count} Feldern";

    public List<string> SelectedFieldNames =>
        Fields.Where(f => f.IsSelected).Select(f => f.Name).ToList();

    /// <param name="isEnabled">Whether the table is sent.</param>
    /// <param name="selectedFields">Selected field names; <c>null</c> = all.</param>
    public void Load(bool isEnabled, IReadOnlyCollection<string>? selectedFields)
    {
        IsEnabled = isEnabled;
        foreach (var field in Fields)
            field.IsSelected =
                field.IsRequired || selectedFields is null || selectedFields.Contains(field.Name);
    }

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var field in Fields)
            field.IsSelected = true;
    }

    [RelayCommand]
    private void SelectNone()
    {
        foreach (var field in Fields)
            field.IsSelected = field.IsRequired;
    }

    partial void OnIsEnabledChanged(bool value) => OnChanged();

    private void OnChanged()
    {
        OnPropertyChanged(nameof(Summary));
        Changed?.Invoke();
    }
}
