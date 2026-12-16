using System.Windows.Markup;

namespace MetronomeApp.Markup;

/// <summary>Provides all values of an enum as a XAML items source.</summary>
public sealed class EnumBindingSourceExtension : MarkupExtension
{
    private readonly Type _enumType;

    public EnumBindingSourceExtension(Type enumType)
    {
        if (!enumType.IsEnum)
        {
            throw new ArgumentException("Type must be an enum.", nameof(enumType));
        }

        _enumType = enumType;
    }

    public override object ProvideValue(IServiceProvider serviceProvider) => Enum.GetValues(_enumType);
}
