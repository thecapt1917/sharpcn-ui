using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SharpCN.Controls;

/// <summary>
/// Cached reflection metadata for a single inspectable property displayed in a <see cref="PropertyGrid"/>.
/// </summary>
public sealed class PropertyDescriptorEntry
{
    /// <summary>Initializes a new instance of the <see cref="PropertyDescriptorEntry"/> class.</summary>
    public PropertyDescriptorEntry(
        PropertyInfo propertyInfo,
        string displayName,
        string category,
        string? description,
        bool isReadOnly)
    {
        PropertyInfo = propertyInfo;
        DisplayName = displayName;
        Category = category;
        Description = description;
        IsReadOnly = isReadOnly;
    }

    /// <summary>Gets the underlying CLR <see cref="PropertyInfo"/>.</summary>
    public PropertyInfo PropertyInfo { get; }

    /// <summary>Gets the human-readable label (from <see cref="DisplayNameAttribute"/> or property name).</summary>
    public string DisplayName { get; }

    /// <summary>Gets the grouping category name (defaults to <c>"General"</c>).</summary>
    public string Category { get; }

    /// <summary>Gets optional help text from <see cref="DescriptionAttribute"/>.</summary>
    public string? Description { get; }

    /// <summary>Gets whether the property is read-only.</summary>
    public bool IsReadOnly { get; }
}

/// <summary>
/// Event arguments raised when a property value is modified inside a <see cref="PropertyGrid"/>.
/// </summary>
public sealed class PropertyGridValueChangedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="PropertyGridValueChangedEventArgs"/> class.</summary>
    public PropertyGridValueChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        string propertyName,
        object? oldValue,
        object? newValue)
        : base(routedEvent, source)
    {
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>Gets the CLR name of the modified property.</summary>
    public string PropertyName { get; }

    /// <summary>Gets the value prior to modification.</summary>
    public object? OldValue { get; }

    /// <summary>Gets the newly applied value.</summary>
    public object? NewValue { get; }
}

/// <summary>
/// A desktop key-value object inspector featuring static reflection caching, live property search,
/// category grouping, and automatic SharpCN editors (<see cref="Input"/>, <see cref="Switch"/>,
/// <see cref="NumberBox"/>, <see cref="Select"/>, <see cref="ColorPicker"/>).
/// </summary>
[TemplatePart(Name = PartRowsHost, Type = typeof(Panel))]
[TemplatePart(Name = PartSearchBox, Type = typeof(Input))]
public class PropertyGrid : Control
{
    private const string PartRowsHost = "PART_RowsHost";
    private const string PartSearchBox = "PART_SearchBox";

    private static readonly ConcurrentDictionary<Type, IReadOnlyList<PropertyDescriptorEntry>> TypeCache = new();

    private Panel? _rowsHost;
    private Input? _searchBox;

    /// <summary>Identifies the <see cref="SelectedObject"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedObjectProperty =
        DependencyProperty.Register(
            nameof(SelectedObject),
            typeof(object),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(null, OnRebuildNeeded));

    /// <summary>Identifies the <see cref="SearchText"/> dependency property.</summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRebuildNeeded));

    /// <summary>Identifies the <see cref="ShowSearchBox"/> dependency property.</summary>
    public static readonly DependencyProperty ShowSearchBoxProperty =
        DependencyProperty.Register(
            nameof(ShowSearchBox),
            typeof(bool),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowCategories"/> dependency property.</summary>
    public static readonly DependencyProperty ShowCategoriesProperty =
        DependencyProperty.Register(
            nameof(ShowCategories),
            typeof(bool),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(true, OnRebuildNeeded));

    /// <summary>Identifies the <see cref="ShowDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ShowDescriptionProperty =
        DependencyProperty.Register(
            nameof(ShowDescription),
            typeof(bool),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(new CornerRadius(8)));

    private static readonly DependencyPropertyKey ActivePropertyNamePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ActivePropertyName),
            typeof(string),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the <see cref="ActivePropertyName"/> dependency property.</summary>
    public static readonly DependencyProperty ActivePropertyNameProperty = ActivePropertyNamePropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ActivePropertyDescriptionPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(ActivePropertyDescription),
            typeof(string),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata("Select a property to inspect its details."));

    /// <summary>Identifies the <see cref="ActivePropertyDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ActivePropertyDescriptionProperty = ActivePropertyDescriptionPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey VisiblePropertyCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(VisiblePropertyCount),
            typeof(int),
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(0));

    /// <summary>Identifies the <see cref="VisiblePropertyCount"/> dependency property.</summary>
    public static readonly DependencyProperty VisiblePropertyCountProperty = VisiblePropertyCountPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="PropertyValueChanged"/> routed event.</summary>
    public static readonly RoutedEvent PropertyValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PropertyValueChanged),
            RoutingStrategy.Bubble,
            typeof(EventHandler<PropertyGridValueChangedEventArgs>),
            typeof(PropertyGrid));

    static PropertyGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(typeof(PropertyGrid)));
    }

    /// <summary>Gets or sets the target object whose public properties are inspected and edited.</summary>
    public object? SelectedObject
    {
        get => GetValue(SelectedObjectProperty);
        set => SetValue(SelectedObjectProperty, value);
    }

    /// <summary>Gets or sets the live search filter applied to property names and categories.</summary>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <summary>Gets or sets whether the top search input bar is visible.</summary>
    public bool ShowSearchBox
    {
        get => (bool)GetValue(ShowSearchBoxProperty);
        set => SetValue(ShowSearchBoxProperty, value);
    }

    /// <summary>Gets or sets whether properties are grouped under category headers.</summary>
    public bool ShowCategories
    {
        get => (bool)GetValue(ShowCategoriesProperty);
        set => SetValue(ShowCategoriesProperty, value);
    }

    /// <summary>Gets or sets whether the bottom description panel is visible.</summary>
    public bool ShowDescription
    {
        get => (bool)GetValue(ShowDescriptionProperty);
        set => SetValue(ShowDescriptionProperty, value);
    }

    /// <summary>Gets or sets the outer corner radius of the property grid border.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets the display name of the currently focused or hovered property.</summary>
    public string ActivePropertyName
    {
        get => (string)GetValue(ActivePropertyNameProperty);
        private set => SetValue(ActivePropertyNamePropertyKey, value);
    }

    /// <summary>Gets the description of the currently focused or hovered property.</summary>
    public string ActivePropertyDescription
    {
        get => (string)GetValue(ActivePropertyDescriptionProperty);
        private set => SetValue(ActivePropertyDescriptionPropertyKey, value);
    }

    /// <summary>Gets the number of properties currently visible after filtering.</summary>
    public int VisiblePropertyCount
    {
        get => (int)GetValue(VisiblePropertyCountProperty);
        private set => SetValue(VisiblePropertyCountPropertyKey, value);
    }

    /// <summary>Occurs when an editor modifies a property on <see cref="SelectedObject"/>.</summary>
    public event EventHandler<PropertyGridValueChangedEventArgs> PropertyValueChanged
    {
        add => AddHandler(PropertyValueChangedEvent, value);
        remove => RemoveHandler(PropertyValueChangedEvent, value);
    }

    /// <summary>
    /// Returns cached, sorted inspectable property metadata for <paramref name="type"/>,
    /// respecting <see cref="BrowsableAttribute"/>, <see cref="CategoryAttribute"/>,
    /// <see cref="DisplayNameAttribute"/>, <see cref="DescriptionAttribute"/>, and <see cref="ReadOnlyAttribute"/>.
    /// </summary>
    public static IReadOnlyList<PropertyDescriptorEntry> InspectType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return TypeCache.GetOrAdd(type, static t =>
        {
            PropertyInfo[] props = t.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var list = new List<PropertyDescriptorEntry>(props.Length);

            foreach (PropertyInfo prop in props)
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                {
                    continue;
                }

                var browsable = prop.GetCustomAttribute<BrowsableAttribute>();
                if (browsable is not null && !browsable.Browsable)
                {
                    continue;
                }

                string? attrDisplayName = prop.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName;
                string displayName = string.IsNullOrWhiteSpace(attrDisplayName) ? prop.Name : attrDisplayName;

                string? attrCategory = prop.GetCustomAttribute<CategoryAttribute>()?.Category;
                string category = string.IsNullOrWhiteSpace(attrCategory) ? "General" : attrCategory;

                string? description = prop.GetCustomAttribute<DescriptionAttribute>()?.Description;
                bool isReadOnly = !prop.CanWrite ||
                                  prop.SetMethod is null ||
                                  !prop.SetMethod.IsPublic ||
                                  (prop.GetCustomAttribute<ReadOnlyAttribute>()?.IsReadOnly ?? false);

                list.Add(new PropertyDescriptorEntry(prop, displayName, category, description, isReadOnly));
            }

            return list
                .OrderBy(static p => p.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(static p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        });
    }

    /// <summary>
    /// Filters property metadata entries by case-insensitive substring match against display name, CLR name, or category.
    /// </summary>
    public static IReadOnlyList<PropertyDescriptorEntry> FilterEntries(
        IReadOnlyList<PropertyDescriptorEntry> entries,
        string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return entries;
        }

        string q = query.Trim();
        return entries
            .Where(e =>
                e.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.PropertyInfo.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.Category.Contains(q, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_searchBox is not null)
        {
            _searchBox.TextChanged -= OnSearchBoxTextChanged;
        }

        base.OnApplyTemplate();

        _rowsHost = GetTemplateChild(PartRowsHost) as Panel;
        _searchBox = GetTemplateChild(PartSearchBox) as Input;

        if (_searchBox is not null)
        {
            _searchBox.Text = SearchText ?? string.Empty;
            _searchBox.TextChanged += OnSearchBoxTextChanged;
        }

        RebuildRows();
    }

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_searchBox is not null && SearchText != _searchBox.Text)
        {
            SearchText = _searchBox.Text;
        }
    }

    private static void OnRebuildNeeded(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PropertyGrid grid)
        {
            if (e.Property == SearchTextProperty && grid._searchBox is not null && grid._searchBox.Text != (string?)e.NewValue)
            {
                grid._searchBox.Text = (string?)e.NewValue ?? string.Empty;
            }

            grid.RebuildRows();
        }
    }

    private void RebuildRows()
    {
        if (_rowsHost is null)
        {
            return;
        }

        _rowsHost.Children.Clear();
        object? target = SelectedObject;
        if (target is null)
        {
            VisiblePropertyCount = 0;
            ActivePropertyName = string.Empty;
            ActivePropertyDescription = "No object selected.";
            return;
        }

        IReadOnlyList<PropertyDescriptorEntry> all = InspectType(target.GetType());
        IReadOnlyList<PropertyDescriptorEntry> filtered = FilterEntries(all, SearchText);
        VisiblePropertyCount = filtered.Count;

        if (filtered.Count == 0)
        {
            var emptyText = new TextBlock
            {
                Text = "No matching properties.",
                Margin = new Thickness(12, 16, 12, 16),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            emptyText.SetResourceReference(TextBlock.ForegroundProperty, "Sh.Brush.MutedForeground");
            _rowsHost.Children.Add(emptyText);
            return;
        }

        string? currentCategory = null;
        foreach (PropertyDescriptorEntry entry in filtered)
        {
            if (ShowCategories && !string.Equals(currentCategory, entry.Category, StringComparison.OrdinalIgnoreCase))
            {
                currentCategory = entry.Category;
                _rowsHost.Children.Add(CreateCategoryHeader(currentCategory));
            }

            _rowsHost.Children.Add(CreatePropertyRow(target, entry));
        }
    }

    private static Border CreateCategoryHeader(string category)
    {
        var border = new Border
        {
            Padding = new Thickness(12, 6, 12, 6),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        border.SetResourceReference(Border.BackgroundProperty, "Sh.Brush.Muted");
        border.SetResourceReference(Border.BorderBrushProperty, "Sh.Brush.Border");

        var text = new TextBlock
        {
            Text = category.ToUpperInvariant(),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Sh.Brush.MutedForeground");
        border.Child = text;
        return border;
    }

    private Border CreatePropertyRow(object target, PropertyDescriptorEntry entry)
    {
        var rowBorder = new Border
        {
            Padding = new Thickness(12, 7, 12, 7),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Background = Brushes.Transparent
        };
        rowBorder.SetResourceReference(Border.BorderBrushProperty, "Sh.Brush.Border");

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.42, GridUnitType.Star), MinWidth = 100 });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.58, GridUnitType.Star) });

        var label = new TextBlock
        {
            Text = entry.DisplayName,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = entry.Description ?? entry.DisplayName
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, entry.IsReadOnly ? "Sh.Brush.MutedForeground" : "Sh.Brush.Foreground");
        Grid.SetColumn(label, 0);
        grid.Children.Add(label);

        FrameworkElement editor = CreateEditor(target, entry);
        editor.IsEnabled = !entry.IsReadOnly;
        Grid.SetColumn(editor, 2);
        grid.Children.Add(editor);

        rowBorder.MouseEnter += (_, _) => SetActiveDescriptor(entry);
        rowBorder.GotKeyboardFocus += (_, _) => SetActiveDescriptor(entry);

        rowBorder.Child = grid;
        return rowBorder;
    }

    private void SetActiveDescriptor(PropertyDescriptorEntry entry)
    {
        ActivePropertyName = entry.DisplayName;
        ActivePropertyDescription = string.IsNullOrWhiteSpace(entry.Description)
            ? $"{entry.PropertyInfo.PropertyType.Name} property in {entry.Category}."
            : entry.Description;
    }

    private FrameworkElement CreateEditor(object target, PropertyDescriptorEntry entry)
    {
        Type propType = Nullable.GetUnderlyingType(entry.PropertyInfo.PropertyType) ?? entry.PropertyInfo.PropertyType;
        object? currentValue = entry.PropertyInfo.GetValue(target);

        if (propType == typeof(bool))
        {
            var sw = new Switch
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                IsChecked = currentValue is true
            };
            sw.Checked += (_, _) => ApplyValue(target, entry, true);
            sw.Unchecked += (_, _) => ApplyValue(target, entry, false);
            return sw;
        }

        if (propType.IsEnum)
        {
            var select = new Select
            {
                MinHeight = 30
            };
            foreach (object enumVal in Enum.GetValues(propType))
            {
                select.Items.Add(new SelectItem { Content = enumVal.ToString(), Value = enumVal });
            }

            select.SelectedValue = currentValue;
            select.SelectionChanged += (_, _) =>
            {
                if (select.SelectedValue is not null)
                {
                    ApplyValue(target, entry, select.SelectedValue);
                }
            };
            return select;
        }

        if (propType == typeof(Color))
        {
            var picker = new ColorPicker
            {
                MinHeight = 30,
                SelectedColor = currentValue is Color c ? c : Colors.Black
            };
            picker.SelectedColorChanged += (_, e) => ApplyValue(target, entry, e.NewValue);
            return picker;
        }

        if (IsNumericType(propType))
        {
            bool isIntegral = propType is { } t && (t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte));
            var numBox = new NumberBox
            {
                MinHeight = 30,
                DecimalPlaces = isIntegral ? 0 : 2,
                Step = isIntegral ? 1.0 : 0.1,
                Value = currentValue is not null ? Convert.ToDouble(currentValue, System.Globalization.CultureInfo.InvariantCulture) : 0.0
            };
            numBox.ValueChanged += (_, e) =>
            {
                try
                {
                    object converted = Convert.ChangeType(e.NewValue, propType, System.Globalization.CultureInfo.InvariantCulture);
                    ApplyValue(target, entry, converted);
                }
                catch
                {
                    // Ignore out-of-range conversion failures for narrow numeric types.
                }
            };
            return numBox;
        }

        var input = new Input
        {
            MinHeight = 30,
            Text = currentValue?.ToString() ?? string.Empty
        };
        if (propType == typeof(string) && !entry.IsReadOnly)
        {
            input.LostKeyboardFocus += (_, _) => ApplyValue(target, entry, input.Text);
            input.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter)
                {
                    ApplyValue(target, entry, input.Text);
                }
            };
        }
        else if (propType != typeof(string))
        {
            input.IsReadOnly = true;
        }

        return input;
    }

    private void ApplyValue(object target, PropertyDescriptorEntry entry, object? newValue)
    {
        if (entry.IsReadOnly)
        {
            return;
        }

        object? oldValue;
        try
        {
            oldValue = entry.PropertyInfo.GetValue(target);
        }
        catch
        {
            return;
        }

        if (Equals(oldValue, newValue))
        {
            return;
        }

        try
        {
            entry.PropertyInfo.SetValue(target, newValue);
        }
        catch
        {
            // A property setter that validates and throws must not crash the inspector.
            return;
        }

        RaiseEvent(new PropertyGridValueChangedEventArgs(
            PropertyValueChangedEvent,
            this,
            entry.PropertyInfo.Name,
            oldValue,
            newValue));
    }

    private static bool IsNumericType(Type t) =>
        t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) ||
        t == typeof(double) || t == typeof(float) || t == typeof(decimal);
}
