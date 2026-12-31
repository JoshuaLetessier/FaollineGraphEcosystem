using System;

namespace Faolline.Accessibility
{
    /// <summary>
    /// Serializable copy of the saved reading settings (field names are those of graphdialoguesystem 0.30.0), for the game's own save system (works with
    /// <c>JsonUtility</c>). Its defaults are the settings' defaults.
    /// </summary>
    [Serializable]
    public sealed class ReadingSettingsData
    {
        public float textSpeed = 1f;
        public bool instantText;
        public AutoAdvanceMode autoAdvance = AutoAdvanceMode.Authored;
        public float autoAdvanceDelay = -1f;
        public float delayPerCharacter;
        public float choiceTimeMultiplier = 1f;
        public bool noChoiceTimeLimit;
        public float textScale = 1f;
        public float pressDelay;
        public float backgroundOpacity = -1f;
        public int highContrast = -1;
        public bool captionSounds;
        public bool captionAmbience;
        public bool captionMusic;
        public float masterVolume = 1f;
        public System.Collections.Generic.List<VolumeSetting> volumes = new System.Collections.Generic.List<VolumeSetting>();
        public bool flashes = true;
        public float cameraEffects = 1f;
        public bool backgroundMovement = true;
    }
}
