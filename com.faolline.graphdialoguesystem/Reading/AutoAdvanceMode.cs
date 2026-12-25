namespace Faolline.GraphDialogue.Reading
{
    /// <summary>The player's choice about lines advancing by themselves.</summary>
    public enum AutoAdvanceMode
    {
        /// <summary>Whatever the game's author set on the dialogue component.</summary>
        Authored,
        /// <summary>Lines advance by themselves.</summary>
        On,
        /// <summary>Lines wait for the player.</summary>
        Off
    }
}
