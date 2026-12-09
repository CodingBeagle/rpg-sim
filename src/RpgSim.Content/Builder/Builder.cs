using MonoGame.Framework.Content.Pipeline.Builder;

namespace RpgSim.Content;

/// <summary>
/// Declares which files in Assets/ are built, and how.
/// </summary>
public sealed class Builder : ContentBuilder
{
    public override IContentCollection GetContentCollection()
    {
        var contentCollection = new ContentCollection();

        // Textures are compiled to .xnb and loaded with ContentManager.Load.
        contentCollection.Include<WildcardRule>("Textures/*.png");

        // Hand-made maps are plain text, copied as they are.
        contentCollection.IncludeCopy<WildcardRule>("Maps/*.txt");

        return contentCollection;
    }
}
