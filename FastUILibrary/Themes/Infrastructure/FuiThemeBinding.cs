using FastUI.FastUILibrary.Themes.Interfaces;
using System;

namespace FastUI.FastUILibrary.Themes.Infrastructure
{
    /// <summary>
    /// Connects a FastUI control to a theme by name and decides
    /// <b>when</b> the theme preset is allowed to be applied.
    ///
    /// Why this class exists:
    /// The Visual Studio designer serializes every visual property
    /// (colors, size, fonts...) into InitializeComponent(). Those values
    /// are the user's final choice. If the theme preset is applied again
    /// while InitializeComponent() runs, or after the handle is created,
    /// it silently overwrites every customization made in the designer.
    ///
    /// Rules enforced here:
    /// - The preset is applied when a control is created (default look).
    /// - The preset is applied when the theme name actually changes.
    /// - The preset is never applied during designer initialization
    ///   (between <see cref="BeginInit"/> and <see cref="EndInit"/>),
    ///   so serialized property values always win.
    /// </summary>
    internal sealed class FuiThemeBinding
    {
        /// <summary>
        /// Callback that copies the preset of the resolved theme
        /// into the owning control.
        /// </summary>
        private readonly Action<IFuiTheme> _applyPreset;

        /// <summary>
        /// True while the designer-generated code is restoring
        /// the control's saved property values.
        /// </summary>
        private bool _isInitializing;

        /// <summary>
        /// Creates a new binding.
        /// </summary>
        /// <param name="defaultThemeName">Theme used when nothing else is selected.</param>
        /// <param name="applyPreset">Copies the theme preset into the owning control.</param>
        public FuiThemeBinding(string defaultThemeName, Action<IFuiTheme> applyPreset)
        {
            Name = defaultThemeName;
            _applyPreset = applyPreset ?? throw new ArgumentNullException(nameof(applyPreset));
        }

        /// <summary>
        /// Name of the currently selected theme.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Selects a theme by name.
        ///
        /// The preset is applied only if the name is different from the
        /// current one and the control is not being initialized by the
        /// designer. Re-assigning the same name is a no-op, which keeps
        /// customized properties intact when old designer code sets
        /// the theme again at startup.
        /// </summary>
        /// <param name="themeName">Name of the theme to select.</param>
        public void Select(string themeName)
        {
            if (string.Equals(Name, themeName, StringComparison.Ordinal))
                return;

            Name = themeName;

            if (!_isInitializing)
                Apply();
        }

        /// <summary>
        /// Applies the preset of the current theme to the control,
        /// overwriting its visual properties.
        /// Does nothing if the theme name is empty or not registered.
        /// </summary>
        public void Apply()
        {
            if (string.IsNullOrEmpty(Name))
                return;

            var theme = FuiThemeRegistry.Get(Name);
            if (theme != null)
                _applyPreset(theme);
        }

        /// <summary>
        /// Marks the start of designer initialization.
        /// Theme changes are recorded but not applied until <see cref="EndInit"/>.
        /// </summary>
        public void BeginInit() => _isInitializing = true;

        /// <summary>
        /// Marks the end of designer initialization.
        /// The preset is intentionally not applied here: the property
        /// values restored by the designer are the user's final choice.
        /// </summary>
        public void EndInit() => _isInitializing = false;
    }
}
