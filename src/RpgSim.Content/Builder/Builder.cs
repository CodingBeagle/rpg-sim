// Entry point of the Content Builder.
//
// Game projects run this at build time (see BuildContent.targets), passing the
// target platform and the source/output folders on the command line. Running it
// with no arguments builds Assets/ for DesktopGL, which is handy for debugging
// content rules on their own.
//
// Docs: https://docs.monogame.net/articles/getting_started/content_pipeline/content_builder/index.html

using Microsoft.Xna.Framework.Content.Pipeline;
using MonoGame.Framework.Content.Pipeline.Builder;

var defaultParams = new ContentBuilderParams
{
    Mode = ContentBuilderMode.Builder,
    WorkingDirectory = $"{AppContext.BaseDirectory}../../", // this project's folder
    SourceDirectory = "Assets",
    Platform = TargetPlatform.DesktopGL,
};

var builder = new Builder();

if (args.Length > 0)
{
    builder.Run(args);
}
else
{
    builder.Run(defaultParams);
}

return builder.FailedToBuild > 0 ? -1 : 0;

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
