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

        // No content yet. Add rules here as assets arrive, for example:
        //   contentCollection.Include<WildcardRule>("Textures/*.png");
        //   contentCollection.IncludeCopy<WildcardRule>("Data/*.json");

        return contentCollection;
    }
}
