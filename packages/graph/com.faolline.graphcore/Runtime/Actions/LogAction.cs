using UnityEngine;

namespace Faolline.GraphCore
{
    /// <summary>Universal action: logs a configurable message to the Unity console when executed. Canonical home in
    /// GraphCore; downstream libs subclass this. A Log action is placed on purpose: its message is always shown.</summary>
    [CreateAssetMenu(menuName = "Faolline/Actions/Log", fileName = "LogAction")]
    public class LogAction : BaseAction
    {
        [SerializeField, Tooltip("Message logged to the Unity console when this action executes (always shown).")]
        private string _message;

        [SerializeField, Tooltip("Category of the message: its part before the first '.' prefixes the " +
            "console line ([GraphCore] …).")]
        private string _category = "GraphCore.LogAction";

        /// <summary>The message logged to the console when this action executes.</summary>
        public string Message { get => _message; set => _message = value; }

        /// <summary>The category this action's message logs under.</summary>
        public string Category { get => _category; set => _category = value; }

        /// <inheritdoc/>
        public override void Execute(BaseContext context) => Debug.Log(Prefixed(_category, _message));

        // The part of the category before its first '.' names the lib: "[GraphCore] …".
        private static string Prefixed(string category, string message)
        {
            message ??= string.Empty;
            var group = string.IsNullOrEmpty(category) ? string.Empty : category.Split('.')[0];
            var prefix = "[" + group + "]";
            return group.Length == 0 || message.StartsWith(prefix) ? message : prefix + " " + message;
        }
    }
}
