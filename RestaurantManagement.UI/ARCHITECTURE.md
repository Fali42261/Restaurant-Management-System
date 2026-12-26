# UI architecture

The MAUI client follows an MVVM-oriented structure.

- **Views** contain MAUI XAML pages and code-behind.
- **ViewModels** expose bindable state and commands to Views.
- **Models** contain request, response, and application data types.
- **Services** contain API clients and application services.
- **Services/Interfaces** contains service contracts used by the application.
- **Configuration** contains centralized application configuration.
- **Constants** contains shared constant values.
- **Validation** contains request validation.
- **Resources** contains images, fonts, styles, app icons, and splash assets.
- **Platforms** contains platform-specific startup and configuration.

Only create a Helpers, Converters, or Repositories folder when the project has real code that belongs there. Empty placeholder folders are intentionally not kept in source control.

Keep business and data-access logic out of Views. Prefer services for API and application operations, and keep ViewModels focused on presentation state and commands. Register dependencies in MauiProgram.cs when dependency injection is introduced.
