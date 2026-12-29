using BepInEx.Configuration;

namespace ShitBucketMod
{
    public enum GrabInputMode
    {
        Grip = 0,
        Trigger = 1,
        Either = 2
    }

    public static class ModConfig
    {
        public static ConfigEntry<bool> ModEnabled;
        public static ConfigEntry<bool> AllowInAnyLobby;
        public static ConfigEntry<bool> SyncOverPhoton;
        public static ConfigEntry<bool> AutoSaveBuckets;
        public static ConfigEntry<bool> AutoLoadBuckets;
        public static ConfigEntry<bool> ShowGuiOnStartup;
        public static ConfigEntry<bool> ShowMiniButtonWhenHidden;

        public static ConfigEntry<float> ThrowForceMultiplier;
        public static ConfigEntry<float> GravityScale;
        public static ConfigEntry<float> Floppiness;
        public static ConfigEntry<float> GrabRadius;

        public static ConfigEntry<bool> StainsStayUntilLicked;
        public static ConfigEntry<float> SplatDuration;
        public static ConfigEntry<float> LickRadius;
        public static ConfigEntry<float> LickSpeed;
        public static ConfigEntry<bool> AllowRemotePlayersToLick;
        public static ConfigEntry<int> MaxSplats;

        public static ConfigEntry<float> DefaultBucketScale;
        public static ConfigEntry<float> SoundVolume;
        public static ConfigEntry<GrabInputMode> GrabButton;
        public static ConfigEntry<bool> PaintbrawlShitMode;

        public static void Bind(ConfigFile config)
        {
            ModEnabled = config.Bind("General", "ModEnabled", true, "Enable or disable GTag Shit Mod.");
            AllowInAnyLobby = config.Bind("General", "AllowInAnyLobby", true, "Allow using the mod in any lobby (otherwise offline & Utilla modded lobbies only).");
            SyncOverPhoton = config.Bind("Multiplayer", "SyncOverPhoton", true, "Sync buckets, held shit, throws, stains, hand stains, and licks with other players who have this mod.");
            AutoSaveBuckets = config.Bind("Buckets", "AutoSaveBuckets", true, "Automatically save bucket placements whenever you place, move, or remove a bucket.");
            AutoLoadBuckets = config.Bind("Buckets", "AutoLoadBuckets", true, "Automatically load saved bucket placements when Gorilla Tag starts.");
            ShowGuiOnStartup = config.Bind("GUI", "ShowGuiOnStartup", true, "Show the desktop GUI on startup (toggle anytime with F8 or Insert).");
            ShowMiniButtonWhenHidden = config.Bind("GUI", "ShowMiniButtonWhenHidden", false, "Show a small corner reopen button when the UI is hidden (off = completely hidden until F8/Insert).");

            ThrowForceMultiplier = config.Bind("Physics", "ThrowForceMultiplier", 1.15f, "Throw release speed multiplier.");
            GravityScale = config.Bind("Physics", "GravityScale", 1.0f, "Gravity scale for thrown shit (1.0 = real gravity).");
            Floppiness = config.Bind("Physics", "Floppiness", 1.1f, "Soft-body droop and jiggle intensity.");
            GrabRadius = config.Bind("Interaction", "GrabRadius", 0.45f, "Reach radius around a bucket mouth to scoop shit.");

            StainsStayUntilLicked = config.Bind("Stains", "StainsStayUntilLicked", true, "Keep shit stains on players, surfaces, and hands until licked off.");
            SplatDuration = config.Bind("Stains", "SplatDuration", 30f, "Seconds before stains auto-fade when StainsStayUntilLicked is disabled.");
            LickRadius = config.Bind("Stains", "LickRadius", 0.21f, "How close your mouth needs to be to lick a stain off a wall or player (in meters).");
            LickSpeed = config.Bind("Stains", "LickSpeed", 0.55f, "How fast licking cleans stains.");
            AllowRemotePlayersToLick = config.Bind("Stains", "AllowRemotePlayersToLick", true, "Allow other players' mouths to visually lick stains when they get close.");
            MaxSplats = config.Bind("Stains", "MaxSplats", 1000, "Maximum simultaneous shit piles/splats (and minimum smear stroke cap) before oldest ones clean up.");

            DefaultBucketScale = config.Bind("Buckets", "DefaultBucketScale", 1.0f, "Default scale for newly placed buckets.");
            SoundVolume = config.Bind("Audio", "SoundVolume", 0.85f, "Master SFX volume (0 to 1).");
            GrabButton = config.Bind("Interaction", "GrabButton", GrabInputMode.Grip, "VR button used to scoop and hold shit (Grip, Trigger, or Either).");
            PaintbrawlShitMode = config.Bind("Paintbrawl", "PaintbrawlShitMode", false, "Client-side: replace Paintbrawl paintballs and paint splashes with color-matched shit.");
        }
    }
}
