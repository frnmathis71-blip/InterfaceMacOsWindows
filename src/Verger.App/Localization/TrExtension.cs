using System.Windows.Markup;
using Verger.Core.Localization;

namespace Verger.App.Localization;

/// <summary>Texte localisé dans le XAML : <c>Text="{loc:Tr Tab.Dock}"</c> (NF-12).</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TrExtension : MarkupExtension
{
    public TrExtension()
    {
    }

    public TrExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => Strings.Get(Key);
}
