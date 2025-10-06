# UI Development Patterns for RoyaClinic

## HTML Label Pattern

### ✅ DO: Use HTML Labels
```html
<!-- For form inputs -->
<label for="FirstName" class="control-label">First Name</label>
<input asp-for="FirstName" class="form-control" />

<!-- For display-only content -->
<label class="control-label font-weight-bold">First Name</label>
<p class="form-control-plaintext">@Model.FirstName</p>

<!-- For table data -->
<td>@item.FirstName</td>
```

### ❌ DON'T: Use Html.DisplayFor
```html
<!-- Avoid this pattern -->
@Html.DisplayFor(modelItem => item.FirstName)
@Html.DisplayFor(model => model.FirstName)
```

## Consistent Patterns

### 1. Table Display
```html
<td>@item.PropertyName</td>
<td>@item.RelatedProperty?.PropertyName</td>
```

### 2. Form Labels
```html
<label for="PropertyName" class="control-label">Display Name</label>
<input asp-for="PropertyName" class="form-control" />
```

### 3. Display-Only Labels
```html
<label class="control-label font-weight-bold">Display Name</label>
<p class="form-control-plaintext">@Model.PropertyName</p>
```

### 4. Status Badges
```html
@if (item.IsActive)
{
    <span class="badge badge-success">Active</span>
}
else
{
    <span class="badge badge-danger">Inactive</span>
}
```

### 5. Action Buttons
```html
<a href="@Url.Action("Details", new { id = item.Id })" class="btn btn-info btn-sm">
    <i class="fas fa-eye"></i>
</a>
<a href="@Url.Action("Edit", new { id = item.Id })" class="btn btn-warning btn-sm">
    <i class="fas fa-edit"></i>
</a>
<a href="@Url.Action("Delete", new { id = item.Id })" class="btn btn-danger btn-sm">
    <i class="fas fa-trash"></i>
</a>
```

## Benefits of HTML Labels

1. **Cleaner Code**: More readable and maintainable
2. **Better Performance**: Direct property access instead of reflection
3. **Consistency**: Uniform approach across all views
4. **Accessibility**: Proper label associations for screen readers
5. **Flexibility**: Easy to customize styling and behavior

## Future Development Guidelines

- Always use `@item.PropertyName` instead of `@Html.DisplayFor()`
- Use `@Model.PropertyName` for single model views
- Use `@item.RelatedProperty?.PropertyName` for nullable navigation properties
- Maintain consistent label styling with `control-label` class
- Use `font-weight-bold` for display-only labels
- Use `form-control-plaintext` for display-only content
