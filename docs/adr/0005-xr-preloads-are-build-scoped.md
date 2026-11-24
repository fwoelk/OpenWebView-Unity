# XR preloaded assets are build-scoped, so they are not committed

A player needs the XR loader settings registered in `PlayerSettings.preloadedAssets` to start XR. The
obvious move is to register them once and commit the result. That is backwards: committing them is what
makes the player ship *without* them.

`XRGeneralBuildProcessor.OnPreprocessBuild` (`com.unity.xr.management`) decides per build:

```csharp
var settingsIncludedInPreloadedAssets = preloadedAssets.Contains(settings);
if (!settingsIncludedInPreloadedAssets && loaderManager.activeLoaders.Count > 0)
    assets.Add(settings); PlayerSettings.SetPreloadedAssets(...);   // registered for this build
else
    CleanOldSettings();                                             // removed from the project
```

and `OnPostprocessBuild` calls `CleanOldSettings()` unconditionally. The package treats the list as
scratch space it borrows for the duration of a build and hands back afterwards.

So with the entries absent, preprocess registers them (the player gets them) and postprocess removes
them (the repo stays clean). With the entries present — committed — preprocess takes the `else`
branch, removes them before the player is packaged, and never re-adds them because the guard already
saw them present. The committed list is not merely redundant; it is the reason the player lacks it.

This is how the entries arrived in the first place: `ad0e5fd` is titled "Added by Unity when building
for Android", and it captured a build interrupted between preprocess and postprocess. Every build after
it inverted the branch, and nothing failed loudly — XR still initialises on Quest without the preload
in `ProjectSettings`, which is why the mistake survived.

Consequences worth knowing: the tracked `ProjectSettings.asset` ends a completed build clean, so a
dirty file after a build means the build was interrupted, not that the setting needs committing. The
pre-commit hook rejects a staged `ProjectSettings.asset` that carries either XR GUID, because presence is
the defect. If a future setup genuinely needs the entries persisted, the
only form that works is a `IPostprocessBuildWithReport` with `callbackOrder > 0`
(`XRGeneralBuildProcessor.callbackOrder` is `0`) re-adding them after the package's cleanup — fighting
the package, and unnecessary while the build itself is what needs them.
