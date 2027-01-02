
using System.Collections.Generic;
using UnityEngine;
using _01.Scripts._01.ThreeMatch;

internal static class Audio
{
    private const string ResourceFolder = "Sound/SFX/AISoundSFX/";
    private static readonly Dictionary<string, AudioClip> Clips = new();
    private static readonly Dictionary<string, float> LastObstacleCue = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        Clips.Clear();
        LastObstacleCue.Clear();
    }

    public static void PlayTab() => PlayButton("button-tab");
    public static void PlayConfirm() => PlayButton("button-confirm");
    public static void PlayCancel() => PlayButton("button-cancel");

    public static void PlayHabitat(Habitat habitat) => PlayButton(HabitatCue(habitat, "texture"));
    public static void PlayCover(Habitat habitat) => Play(HabitatCue(habitat, "cover"));
    public static void PlayReveal(Habitat habitat) => Play(HabitatCue(habitat, "reveal"));
    public static void PlayComboEntry(Habitat habitat) => Play(HabitatCue(habitat, "combo-entry"), combo: true);
    public static void PlayComboImpact() => Play("combo-reveal", combo: true);

    public static void PlayWarning() => PlayObstacle("warning-original-A");
    public static void PlayHabitatChange() => PlayObstacle("morph-step");
    public static void PlayLockCount() => PlayObstacle("count-tick");

    public static void PlayObstacleSpawn(ObstaclePuzzleType type)
    {
        string cue = type switch
        {
            ObstaclePuzzleType.Fixed => "lock-set",
            ObstaclePuzzleType.DeActivated => "inactive-set",
            ObstaclePuzzleType.LockedTwice => "wind-up",
            ObstaclePuzzleType.ChangingHabitat => "morph-set",
            ObstaclePuzzleType.ForcedRowColumn => "gear-engage",
            ObstaclePuzzleType.Infection => "infect-set",
            _ => null,
        };
        PlayObstacle(cue);
    }

    public static void PlayObstacleRemoval(ObstaclePuzzleType type)
    {
        string cue = type switch
        {
            ObstaclePuzzleType.Fixed => "lock-open",
            ObstaclePuzzleType.DeActivated or ObstaclePuzzleType.LockedTwice or ObstaclePuzzleType.ChangingHabitat => "tile-release-magic",
            ObstaclePuzzleType.ForcedRowColumn => "belt-snap",
            ObstaclePuzzleType.Infection => "infect-clear",
            _ => null,
        };
        PlayObstacle(cue);
    }

    public static void PlayAnimal(UnitName unit, Habitat habitat)
    {
        string cue = unit switch
        {
            UnitName.Jellyfish or UnitName.Seaturtle or UnitName.Scorpion or UnitName.Artichare => HabitatCue(habitat, "texture"),
            UnitName.Articfox => "arctic-fox",
            UnitName.Polarbear => "polar-bear",
            _ => unit.ToString().ToLowerInvariant(),
        };

        if (!PlayButton(cue) && SoundManager.Instance)
        {
            SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
        }
    }

    private static string HabitatCue(Habitat habitat, string action)
    {
        return habitat.ToString().ToLowerInvariant() + "-" + action;
    }

    private static void PlayObstacle(string cue)
    {
        if (cue == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (LastObstacleCue.TryGetValue(cue, out float previous) && now - previous < .075f)
        {
            return;
        }

        if (Play(cue))
        {
            LastObstacleCue[cue] = now;
        }
    }

    internal static void PlayButtonFallback(string cue)
    {
        if (cue != null)
        {
            Play(cue, button: true);
        }
        else if (SoundManager.Instance)
        {
            SoundManager.Instance.PlayNormalButton();
        }
    }

    private static bool PlayButton(string cue)
    {
        ButtonAudio.MarkExplicit();
        return Play(cue, button: true);
    }

    private static bool Play(string cue, bool combo = false, bool button = false)
    {
        SoundManager manager = SoundManager.Instance;
        if (!manager)
        {
            return false;
        }

        if (!Clips.TryGetValue(cue, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(ResourceFolder + cue);
            Clips.Add(cue, clip);
        }

        if (!clip)
        {
            return false;
        }

        if (combo)
        {
            manager.PlayComboClip(clip);
        }
        else if (button)
        {
            manager.PlayButtonClip(clip);
        }
        else
        {
            manager.PlaySFX(clip);
        }

        return true;
    }
}
