namespace MiPrefabsPainter.Configuration
{
    // What decides the spin of an instance around the face it landed on. PREFAB
    // keeps whatever the prefab was authored with, RANDOM scatters it, FACE_TARGET
    // turns every instance to look at one scene object, which is how you paint a
    // crowd that all faces the same stage, and ALONG_STROKE turns them to follow
    // the drag, which is how you lay a fence or a path.
    public enum YawMode
    {
        PREFAB, RANDOM, FACE_TARGET, ALONG_STROKE
    }
}
